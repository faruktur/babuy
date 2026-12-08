using System.Text;
using System.Text.Json;
using Confluent.Kafka;

namespace IngestApi.Features;

// Valid and invalid measurements go to separate topics so a rejected payload is kept for
// inspection instead of being dropped; the key is the vehicle id, which keeps one
// vehicle's messages ordered within a partition.
public sealed class MeasurementPublisher(IProducer<string, string> producer)
{
    private const string ValidTopic = "vehicle-measurements";
    private const string InvalidTopic = "vehicle-measurements-invalid";

    public Task PublishValidAsync(Measurement measurement, CancellationToken ct) =>
        PublishAsync(ValidTopic, measurement, null, ct);

    public Task PublishInvalidAsync(Measurement measurement, IEnumerable<string> errors, CancellationToken ct) =>
        PublishAsync(InvalidTopic, measurement, string.Join(',', errors), ct);

    private Task PublishAsync(string topic, Measurement measurement, string? errors, CancellationToken ct)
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

        // Awaited by the caller: the response is only sent once the broker acknowledges.
        return producer.ProduceAsync(topic, message, ct);
    }
}
