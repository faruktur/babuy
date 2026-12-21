using System.Diagnostics;
using System.Text.Json;
using Confluent.Kafka;

namespace MeasurementConsumer.Features;

public sealed class ConsumerWorker(
    IConsumer<string, string> consumer,
    MeasurementStore store,
    ILogger<ConsumerWorker> logger) : BackgroundService
{
    private const string Topic = "vehicle-measurements";

    // Consume blocks the thread, which would hold up host startup on the caller's thread.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => ConsumeLoopAsync(stoppingToken), stoppingToken);

    private async Task ConsumeLoopAsync(CancellationToken ct)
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
                    var measurement = JsonSerializer.Deserialize<Measurement>(
                        result.Message.Value, JsonSerializerOptions.Web)!;

                    await store.StoreAsync(measurement, ct);

                    // Committed only after the row is written, so a crash in between replays
                    // the message.
                    consumer.Commit(result);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // shortcut: logged and skipped so one bad message cannot stop the service.
                    // The offset is left uncommitted, so a restart retries it. Retry policy
                    // and dead-lettering come later.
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
            // Leaves the group right away instead of waiting for the session to time out.
            consumer.Close();
        }
    }
}
