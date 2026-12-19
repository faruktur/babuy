using System.Diagnostics;
using System.Text;
using Confluent.Kafka;
using OpenTelemetry.Context.Propagation;

namespace IngestApi.Features;

// Confluent.Kafka writes no trace context of its own. Without this the chain breaks at the
// broker: every service downstream opens a trace of its own and "where is it slow" stops
// being answerable across the pipeline.
public static class KafkaTracing
{
    public const string SourceName = "IngestApi.Kafka";

    public static readonly ActivitySource Source = new(SourceName);

    // Fixed rather than Propagators.DefaultTextMapPropagator: that one is a noop until the
    // SDK installs one, which would make the header depend on start-up order.
    private static readonly TextMapPropagator Propagator = new TraceContextPropagator();

    public static void Inject(Activity activity, Headers headers) =>
        Propagator.Inject(new PropagationContext(activity.Context, default), headers, Write);

    private static void Write(Headers headers, string key, string value)
    {
        // Removed first: a retried produce would otherwise leave two values under one key and
        // the consumer would read whichever came last.
        headers.Remove(key);
        headers.Add(key, Encoding.UTF8.GetBytes(value));
    }
}
