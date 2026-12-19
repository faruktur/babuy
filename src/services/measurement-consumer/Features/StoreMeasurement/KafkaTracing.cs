using System.Diagnostics;
using System.Text;
using Confluent.Kafka;
using OpenTelemetry.Context.Propagation;

namespace MeasurementConsumer.Features;

// The parent of this work runs in another process and reached us in the message headers.
// Confluent.Kafka does not read them, so the link back to the producer is made by hand;
// without it this service would open a trace of its own on every message.
public static class KafkaTracing
{
    public const string SourceName = "MeasurementConsumer.Kafka";

    public static readonly ActivitySource Source = new(SourceName);

    // Fixed rather than Propagators.DefaultTextMapPropagator: that one is a noop until the
    // SDK installs one, which would make the header depend on start-up order.
    private static readonly TextMapPropagator Propagator = new TraceContextPropagator();

    // A message produced before tracing was switched on carries no context; it starts its own
    // trace instead of being dropped.
    public static ActivityContext ParentOf(Headers? headers) =>
        headers is null ? default : Propagator.Extract(default, headers, Read).ActivityContext;

    private static IEnumerable<string> Read(Headers headers, string key) =>
        headers.TryGetLastBytes(key, out var value) ? [Encoding.UTF8.GetString(value)] : [];
}
