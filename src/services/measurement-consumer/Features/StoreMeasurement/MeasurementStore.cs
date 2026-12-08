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
    private const string Sql = """
        insert into measurements (vehicle_id, measurement_time, lat, lon, speed)
        values ($1, $2, $3, $4, $5)
        on conflict do nothing
        """;

    public async Task StoreAsync(Measurement measurement, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(Sql);

        command.Parameters.AddWithValue(measurement.VehicleId);
        // Npgsql only writes a zero-offset value to timestamptz, so whatever offset the
        // device sent is converted to UTC here.
        command.Parameters.AddWithValue(measurement.MeasurementTime.UtcDateTime);
        command.Parameters.AddWithValue(measurement.Lat);
        command.Parameters.AddWithValue(measurement.Lon);
        command.Parameters.AddWithValue(measurement.Speed);

        var rows = await command.ExecuteNonQueryAsync(ct);

        // Zero rows means the key rejected a duplicate; only real writes are counted.
        Stored.Add(rows);
    }
}
