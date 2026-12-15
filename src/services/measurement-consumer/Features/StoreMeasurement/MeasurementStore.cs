using System.Diagnostics.Metrics;
using Npgsql;

namespace MeasurementConsumer.Features;

// The consumer keeps its own copy of the contract: the two services share a topic, not an assembly.
public record Measurement(
    string VehicleId,
    double Lat,
    double Lon,
    double Speed,
    DateTimeOffset MeasurementTime
);

public sealed class MeasurementStore(NpgsqlDataSource dataSource)
{
    public const string MeterName = "MeasurementConsumer.Measurements";

    private static readonly Meter Meter = new(MeterName);
    private static readonly Counter<long> Stored =
        Meter.CreateCounter<long>("measurements.stored", description: "Measurements written to the database.");

    // The primary key absorbs a replayed message instead of storing it twice.
    private const string InsertSql = """
        insert into measurements (vehicle_id, measurement_time, lat, lon, speed)
        values ($1, $2, $3, $4, $5)
        on conflict do nothing
        """;

    // Read model for the live path: one row per vehicle. The where clause keeps a late
    // message from pulling the row back in time, which would jump the vehicle on the map.
    private const string UpsertLastPositionSql = """
        insert into vehicle_last_position (vehicle_id, measurement_time, lat, lon, speed)
        values ($1, $2, $3, $4, $5)
        on conflict (vehicle_id) do update set
            measurement_time = excluded.measurement_time,
            lat              = excluded.lat,
            lon              = excluded.lon,
            speed            = excluded.speed
        where excluded.measurement_time > vehicle_last_position.measurement_time
        """;

    public async Task StoreAsync(Measurement measurement, CancellationToken ct)
    {
        // Zero rows means the key rejected a duplicate; only real writes are counted.
        Stored.Add(await ExecuteAsync(InsertSql, measurement, ct));

        // Not in one transaction with the insert: the upsert is conditional and idempotent,
        // and the offset is still uncommitted, so a crash in between is fixed by the replay.
        await ExecuteAsync(UpsertLastPositionSql, measurement, ct);
    }

    // Both statements take the same five values in the same order.
    private async Task<int> ExecuteAsync(string sql, Measurement measurement, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(sql);

        command.Parameters.AddWithValue(measurement.VehicleId);
        // Npgsql only writes a zero-offset value to timestamptz, so whatever offset the
        // device sent is converted to UTC here.
        command.Parameters.AddWithValue(measurement.MeasurementTime.UtcDateTime);
        command.Parameters.AddWithValue(measurement.Lat);
        command.Parameters.AddWithValue(measurement.Lon);
        command.Parameters.AddWithValue(measurement.Speed);

        return await command.ExecuteNonQueryAsync(ct);
    }
}
