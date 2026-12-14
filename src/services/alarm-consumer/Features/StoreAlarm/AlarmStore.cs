using System.Diagnostics.Metrics;
using Npgsql;

namespace AlarmConsumer.Features;

// The consumer keeps its own copy of the contract: the services share a topic, not an assembly.
// Type, Value and Threshold are what make the row readable for any alarm type, not just this one.
public record Alarm(
    string VehicleId,
    DateTimeOffset MeasurementTime,
    string Type,
    double Value,
    double Threshold,
    double Lat,
    double Lon
);

public sealed class AlarmStore(NpgsqlDataSource dataSource)
{
    public const string MeterName = "AlarmConsumer.Alarms";

    private static readonly Meter Meter = new(MeterName);
    private static readonly Counter<long> Stored =
        Meter.CreateCounter<long>("alarms.stored", description: "Alarms written to the database.");

    // The primary key absorbs a replayed message instead of storing it twice.
    private const string Sql = """
        insert into alarms (vehicle_id, measurement_time, type, value, threshold, lat, lon)
        values ($1, $2, $3, $4, $5, $6, $7)
        on conflict do nothing
        """;

    public async Task StoreAsync(Alarm alarm, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(Sql);

        command.Parameters.AddWithValue(alarm.VehicleId);
        // Npgsql only writes a zero-offset value to timestamptz, as on the measurements table.
        command.Parameters.AddWithValue(alarm.MeasurementTime.UtcDateTime);
        command.Parameters.AddWithValue(alarm.Type);
        command.Parameters.AddWithValue(alarm.Value);
        command.Parameters.AddWithValue(alarm.Threshold);
        command.Parameters.AddWithValue(alarm.Lat);
        command.Parameters.AddWithValue(alarm.Lon);

        var rows = await command.ExecuteNonQueryAsync(ct);

        // Zero rows means the key rejected a duplicate; only real writes are counted.
        Stored.Add(rows);
    }
}
