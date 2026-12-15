using Npgsql;

namespace LiveData.Features;

// Read model 3: alarm history. Bounded to the newest 50, because an alarm subscription may
// carry no filter at all. The index on measurement_time desc serves the order by.
public sealed class AlarmSnapshot(NpgsqlDataSource dataSource)
{
    private const int Limit = 50;

    // An empty vehicle list means the whole fleet, which "= any(empty)" would not match.
    private const string Sql = """
        select vehicle_id, measurement_time, type, value, threshold, lat, lon
        from alarms
        where cardinality($1::text[]) = 0 or vehicle_id = any($1)
        order by measurement_time desc
        limit $2
        """;

    public async Task<IReadOnlyList<object>> ReadAsync(string[] vehicleIds, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(Sql);
        command.Parameters.AddWithValue(vehicleIds);
        command.Parameters.AddWithValue(Limit);

        var items = new List<object>();

        await using var reader = await command.ExecuteReaderAsync(ct);

        while (await reader.ReadAsync(ct))
        {
            items.Add(new AlarmItem(
                reader.GetString(0),
                reader.GetFieldValue<DateTimeOffset>(1),
                reader.GetString(2),
                reader.GetDouble(3),
                reader.GetDouble(4),
                reader.GetDouble(5),
                reader.GetDouble(6)));
        }

        return items;
    }
}
