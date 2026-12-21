using System.Diagnostics;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;

namespace LiveData.Features;

// Own consumer group, generated at startup: this instance reads every partition, so matching
// can happen in memory with no routing between instances. Nothing is committed.
public sealed class MeasurementFeed(
    [FromKeyedServices(MeasurementFeed.ConsumerKey)] IConsumer<string, string> consumer,
    SubscriptionRegistry registry,
    ILogger<MeasurementFeed> logger) : BackgroundService
{
    public const string ConsumerKey = "measurements";

    private const string Topic = "vehicle-measurements";

    // Consume blocks the thread, which would hold up host startup on the caller's thread.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);

    private void ConsumeLoop(CancellationToken ct)
    {
        consumer.Subscribe(Topic);

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var result = consumer.Consume(ct);

                // Rejoins the trace the producer opened; the link travelled in the headers.
                using var activity = KafkaTracing.Source.StartActivity(
                    $"{Topic} process", ActivityKind.Consumer, KafkaTracing.ParentOf(result.Message.Headers));

                try
                {
                    // The topic's JSON matches PositionItem field for field, so there is
                    // nothing to map.
                    var item = JsonSerializer.Deserialize<PositionItem>(
                        result.Message.Value, JsonSerializerOptions.Web)!;

                    // The record timestamp is the moment ingest took the request; it travels
                    // with the message so the latency can be measured at the socket write.
                    registry.Publish(item with
                    {
                        IngestionTime = DateTimeOffset.FromUnixTimeMilliseconds(
                            result.Message.Timestamp.UnixTimestampMs)
                    });
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // shortcut: logged and skipped. There is no replay on the live path; the
                    // vehicle's next measurement carries it forward.
                    logger.LogError(ex, "Measurement at offset {Offset} skipped.", result.Offset.Value);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
        finally
        {
            consumer.Close();
        }
    }
}
