using System.Text.Json.Serialization;

namespace LiveData.Features;

// One verb, a filter dictionary that can grow: a new dashboard type is a new field in the
// filter, not a new message type.
public record ClientMessage(string? Type, string? Id, string? What, Filter? Where, Delivery? How);

// Today only vehicleIds. Required for position, optional for alarm, where empty means the
// whole fleet.
public record Filter(string[]? VehicleIds);

public record Delivery(int? EveryMs);

// The items the two feeds carry. Both match the JSON on their topic field for field, so a
// message read from Kafka is sent on without a mapping step.
public record PositionItem(
    string VehicleId,
    double Lat,
    double Lon,
    double Speed,
    DateTimeOffset MeasurementTime
)
{
    // Taken from the Kafka record, not from the topic's JSON, and kept out of what goes to the
    // client: it exists so the socket writer can measure how long the message took to get
    // there. Null on snapshot items, which are read from the database and have no arrival time.
    [JsonIgnore]
    public DateTimeOffset? IngestionTime { get; init; }
}

// VehicleId + MeasurementTime + Type is the deduplication key: an alarm that also appeared in
// the snapshot is recognisable by it.
public record AlarmItem(
    string VehicleId,
    DateTimeOffset MeasurementTime,
    string Type,
    double Value,
    double Threshold,
    double Lat,
    double Lon
)
{
    // As on PositionItem: carried for the latency measurement, never serialised.
    [JsonIgnore]
    public DateTimeOffset? IngestionTime { get; init; }
}

// snapshot or delta. Seq is only on alarm deltas; position has nothing to detect a gap with
// and nothing to do about one.
public record Outbound(
    string Type,
    string Id,
    IReadOnlyList<object> Items,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? Seq = null
);
