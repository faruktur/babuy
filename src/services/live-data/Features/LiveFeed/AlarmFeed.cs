using System.Diagnostics;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;

namespace LiveData.Features;

// Second group on the second topic, same rules as MeasurementFeed: its own group id, starts
// at the tip, commits nothing.
public sealed class AlarmFeed(
    [FromKeyedServices(AlarmFeed.ConsumerKey)] IConsumer<string, string> consumer,
    SubscriptionRegistry registry,
    ILogger<AlarmFeed> logger) : BackgroundService
{
    public const string ConsumerKey = "alarms";

    private const string Topic = "vehicle-alarms";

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
                    // The topic's JSON matches AlarmItem field for field.
                    var item = JsonSerializer.Deserialize<AlarmItem>(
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
                    // shortcut: logged and skipped, as on the measurement feed.
                    logger.LogError(ex, "Alarm at offset {Offset} skipped.", result.Offset.Value);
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
