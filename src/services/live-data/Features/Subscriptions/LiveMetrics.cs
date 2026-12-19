using System.Diagnostics.Metrics;

namespace LiveData.Features;

// Shared by the feeds, the subscriptions and the socket writer, which is why the meter does
// not live on one of them.
public static class LiveMetrics
{
    public const string MeterName = "LiveData.Subscriptions";

    public const string Position = "position";
    public const string Alarm = "alarm";

    private static readonly Meter Meter = new(MeterName);

    // Measured where the socket write completes, not where the message is read from Kafka:
    // the conflation window and a slow client's queue are part of what the user waits for.
    private static readonly Histogram<double> PathDelay =
        Meter.CreateHistogram<double>(
            "live.path.delay",
            unit: "s",
            description: "Seconds between a measurement arriving at ingest and reaching a client.",
            // 5 is a boundary because the budget is 5 seconds: a quantile can only answer
            // "are we inside it" if the bucket ends exactly there. The default boundaries put
            // everything under 5s in one bucket, so p95 reported ~4.75s while the real delay
            // was a quarter of a second, and the alarm could not fire until the true value
            // passed 5s by a wide margin. Below the budget the steps follow the two paths:
            // alarms flush at once and land in the low buckets, positions wait out the publish
            // window and gather around one second.
            advice: new InstrumentAdvice<double>
            {
                HistogramBucketBoundaries =
                    [0.025, 0.05, 0.1, 0.25, 0.5, 0.75, 1, 1.5, 2, 3, 5, 7.5, 10]
            });

    // The companion the delay histogram needs: a position replaced inside the window is never
    // sent, so it never enters the histogram. Without this counter the delay improves while the
    // system sheds load.
    private static readonly Counter<long> PositionsDropped =
        Meter.CreateCounter<long>(
            "live.positions.dropped",
            description: "Positions replaced by a newer one before they were sent.");

    public static void RecordDelay(DateTimeOffset ingestionTime, string feed)
    {
        var delay = (DateTimeOffset.UtcNow - ingestionTime).TotalSeconds;

        // Two processes, two clocks: on one host they are the same clock, but once the
        // services sit on separate nodes a clock ahead of this one yields a negative delay,
        // which a histogram cannot hold.
        if (delay >= 0) PathDelay.Record(delay, new KeyValuePair<string, object?>("feed", feed));
    }

    public static void CountDroppedPosition() => PositionsDropped.Add(1);
}
