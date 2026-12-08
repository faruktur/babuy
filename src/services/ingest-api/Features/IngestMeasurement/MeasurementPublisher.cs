using System.Diagnostics.Metrics;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;

namespace IngestApi.Features;

// Valid and invalid measurements go to separate topics so a rejected payload is kept for
// inspection instead of being dropped; the key is the vehicle id, which keeps one
// vehicle's messages ordered within a partition.
public sealed class MeasurementPublisher(IProducer<string, string> producer)
{
    public const string MeterName = "IngestApi.Measurements";

    private const string ValidTopic = "vehicle-measurements";
    private const string InvalidTopic = "vehicle-measurements-invalid";

    private static readonly Meter Meter = new(MeterName);
    private static readonly Counter<long> Published =
        Meter.CreateCounter<long>("measurements.published", description: "Measurements written to Kafka.");

    public Task PublishValidAsync(Measurement measurement, CancellationToken ct) =>
        PublishAsync(ValidTopic, measurement, null, ct);

    public Task PublishInvalidAsync(Measurement measurement, IEnumerable<string> errors, CancellationToken ct) =>
        PublishAsync(InvalidTopic, measurement, string.Join(',', errors), ct);

    private async Task PublishAsync(string topic, Measurement measurement, string? errors, CancellationToken ct)
    {
        var message = new Message<string, string>
        {
            Key = measurement.VehicleId ?? string.Empty,
            // Web defaults: camelCase on the wire, matching what the endpoint accepts.
            Value = JsonSerializer.Serialize(measurement, JsonSerializerOptions.Web)
        };

        if (errors is not null)
        {
            message.Headers = new Headers { { "validation-errors", Encoding.UTF8.GetBytes(errors) } };
        }

        // Awaited: the response is only sent once the broker acknowledges, and the counter
        // only counts what the broker actually took.
        await producer.ProduceAsync(topic, message, ct);

        Published.Add(1, new KeyValuePair<string, object?>("topic", topic));
    }
}
