using System.Diagnostics;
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

    // Data quality, not performance: how far behind the device's own clock is by the time its
    // message arrives. Carries network time and device clock drift together.
    private static readonly Histogram<double> DeviceDelay =
        Meter.CreateHistogram<double>(
            "measurements.device.delay",
            unit: "s",
            description: "Seconds between the device's measurement time and its arrival here.");

    public Task PublishValidAsync(Measurement measurement, DateTimeOffset ingestionTime, CancellationToken ct) =>
        PublishAsync(ValidTopic, measurement, null, ingestionTime, ct);

    public Task PublishInvalidAsync(
        Measurement measurement, IEnumerable<string> errors, DateTimeOffset ingestionTime, CancellationToken ct) =>
        PublishAsync(InvalidTopic, measurement, string.Join(',', errors), ingestionTime, ct);

    private async Task PublishAsync(
        string topic, Measurement measurement, string? errors, DateTimeOffset ingestionTime, CancellationToken ct)
    {
        // Its own span, because the broker acknowledgement is inside the caller's wait and
        // belongs on the timeline. It is also the context the consumers will attach to.
        using var activity = KafkaTracing.Source.StartActivity($"{topic} publish", ActivityKind.Producer);

        var message = new Message<string, string>
        {
            Key = measurement.VehicleId ?? string.Empty,
            // Web defaults: camelCase on the wire, matching what the endpoint accepts.
            Value = JsonSerializer.Serialize(measurement, JsonSerializerOptions.Web),
            // The arrival moment reaches every consumer on the record itself, so the live path
            // latency can be measured without adding a field to the payload. Kept only because
            // the topics leave message.timestamp.type at CreateTime; LogAppendTime would have
            // the broker overwrite this with its own clock.
            Timestamp = new Timestamp(ingestionTime.ToUnixTimeMilliseconds(), TimestampType.CreateTime)
        };

        if (errors is not null)
        {
            message.Headers = new Headers { { "validation-errors", Encoding.UTF8.GetBytes(errors) } };
        }

        // The one place the trace crosses the broker. Current rather than the span above, so
        // the headers still carry the incoming request when this source has no listener.
        if (Activity.Current is { } current)
        {
            message.Headers ??= new Headers();
            KafkaTracing.Inject(current, message.Headers);
        }

        // Awaited: the response is only sent once the broker acknowledges, and the counter
        // only counts what the broker actually took.
        await producer.ProduceAsync(topic, message, ct);

        Published.Add(1, new KeyValuePair<string, object?>("topic", topic));

        // shortcut: a device clock running ahead produces a negative delay, which a histogram
        // cannot hold; such a message is left out instead of counted. Revisit when this metric
        // gets a consumer and the share of skewed clocks matters.
        if (measurement.MeasurementTime is { } measuredAt)
        {
            var delay = (ingestionTime - measuredAt).TotalSeconds;

            if (delay >= 0) DeviceDelay.Record(delay);
        }
    }
}
