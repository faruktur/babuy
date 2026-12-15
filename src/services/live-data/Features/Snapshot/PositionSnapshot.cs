using Npgsql;

namespace LiveData.Features;

// Read model 2: one row per vehicle, written by measurement-consumer. No size limit needed --
// the subscription is already narrowed by vehicleIds.
public sealed class PositionSnapshot(NpgsqlDataSource dataSource)
{
    private const string Sql = """
        select vehicle_id, lat, lon, speed, measurement_time
        from vehicle_last_position
        where vehicle_id = any($1)
        """;

    public async Task<IReadOnlyList<object>> ReadAsync(string[] vehicleIds, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(Sql);
        command.Parameters.AddWithValue(vehicleIds);

        var items = new List<object>();

        await using var reader = await command.ExecuteReaderAsync(ct);

        while (await reader.ReadAsync(ct))
        {
            items.Add(new PositionItem(
                reader.GetString(0),
                reader.GetDouble(1),
                reader.GetDouble(2),
                reader.GetDouble(3),
                reader.GetFieldValue<DateTimeOffset>(4)));
        }

        return items;
    }
}
