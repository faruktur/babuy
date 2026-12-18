using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace LiveData.Features;

public sealed class WebSocketHandler(
    SubscriptionRegistry registry,
    PositionSnapshot positions,
    AlarmSnapshot alarms,
    ILogger<WebSocketHandler> logger)
{
    private const int DefaultEveryMs = 1000;
    private const int MinimumEveryMs = 100;

    // A subscription and the timer that flushes it; alarm subscriptions have no timer.
    private sealed record Open(Subscription Subscription, PeriodicTimer? Timer);

    public async Task HandleAsync(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var ct = context.RequestAborted;

        // shortcut: unbounded. A slow client can grow this without limit; per-connection
        // queue bounds and overflow behaviour are a later task.
        var outbound = Channel.CreateUnbounded<Outbound>(new UnboundedChannelOptions { SingleReader = true });
        var writer = WriteLoopAsync(socket, outbound.Reader, ct);

        var open = new Dictionary<string, Open>();

        try
        {
            await ReadLoopAsync(socket, outbound.Writer, open, ct);
        }
        finally
        {
            // The subscription's life is the connection's life: nothing is left behind.
            foreach (var entry in open.Values)
            {
                registry.Remove(entry.Subscription);
                entry.Timer?.Dispose();
            }

            outbound.Writer.TryComplete();
            await writer;
        }
    }

    private async Task ReadLoopAsync(
        WebSocket socket,
        ChannelWriter<Outbound> outbound,
        Dictionary<string, Open> open,
        CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var text = await ReceiveTextAsync(socket, ct);
                if (text is null) return;

                ClientMessage? message;

                try
                {
                    message = JsonSerializer.Deserialize<ClientMessage>(text, JsonSerializerOptions.Web);
                }
                catch (JsonException ex)
                {
                    // shortcut: logged and ignored, the connection stays open. The protocol
                    // has no error frame in this slice.
                    logger.LogWarning(ex, "Unreadable client message ignored.");
                    continue;
                }

                switch (message?.Type)
                {
                    case "subscribe":
                        await SubscribeAsync(message, outbound, open, ct);
                        break;
                    case "unsubscribe":
                        Unsubscribe(message, open);
                        break;
                    default:
                        logger.LogWarning("Client message of type {Type} ignored.", message?.Type);
                        break;
                }
            }
        }
        catch (OperationCanceledException ex)
        {
            // The client went away.
            logger.LogInformation(ex, "OperationCanceledException Disconnected by client.");
        }
        catch (WebSocketException ex)
        {
            logger.LogInformation(ex, "Connection closed while reading.");
        }
    }

    private async Task SubscribeAsync(
        ClientMessage message,
        ChannelWriter<Outbound> outbound,
        Dictionary<string, Open> open,
        CancellationToken ct)
    {
        var id = message.Id;
        var what = message.What;
        var vehicleIds = message.Where?.VehicleIds ?? [];

        if (string.IsNullOrWhiteSpace(id) || open.ContainsKey(id))
        {
            logger.LogWarning("subscribe with a missing or already used id {Id} ignored.", id);
            return;
        }

        if (what is not (Subscription.Position or Subscription.Alarm))
        {
            logger.LogWarning("subscribe for unknown what {What} ignored.", what);
            return;
        }

        // position without a filter would mean the whole fleet, which this slice does not serve.
        if (what == Subscription.Position && vehicleIds.Length == 0)
        {
            logger.LogWarning("position subscribe without vehicleIds ignored.");
            return;
        }

        var subscription = new Subscription(id, what, [.. vehicleIds], outbound);

        // Registered before the snapshot is read: events from here on are held, not dropped.
        registry.Add(subscription);

        IReadOnlyList<object> snapshot = what == Subscription.Position
            ? await positions.ReadAsync(vehicleIds, ct)
            : await alarms.ReadAsync(vehicleIds, ct);

        subscription.GoLive(snapshot);

        PeriodicTimer? timer = null;

        if (what == Subscription.Position)
        {
            var everyMs = Math.Max(MinimumEveryMs, message.How?.EveryMs ?? DefaultEveryMs);
            timer = new PeriodicTimer(TimeSpan.FromMilliseconds(everyMs));
            _ = FlushLoopAsync(timer, subscription, ct);
        }

        open[id] = new Open(subscription, timer);
    }

    private void Unsubscribe(ClientMessage message, Dictionary<string, Open> open)
    {
        if (message.Id is null || !open.Remove(message.Id, out var entry))
        {
            logger.LogWarning("unsubscribe for unknown id {Id} ignored.", message.Id);
            return;
        }

        registry.Remove(entry.Subscription);
        // Ends the flush loop.
        entry.Timer?.Dispose();
    }

    private static async Task FlushLoopAsync(PeriodicTimer timer, Subscription subscription, CancellationToken ct)
    {
        try
        {
            while (await timer.WaitForNextTickAsync(ct)) subscription.Flush();
        }
        catch (OperationCanceledException)
        {
            // Connection closing.
        }
    }

    // One writer per socket: every subscription queues into the channel and only this loop
    // writes, so snapshot and delta cannot interleave.
    private static async Task WriteLoopAsync(WebSocket socket, ChannelReader<Outbound> reader, CancellationToken ct)
    {
        try
        {
            await foreach (var message in reader.ReadAllAsync(ct))
            {
                var bytes = JsonSerializer.SerializeToUtf8Bytes(message, JsonSerializerOptions.Web);
                await socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, ct);

                RecordDelivered(message);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException)
        {
            // The client went away; the read loop ends on the same event.
        }
    }

    // One observation per item, not per message: a position delta carries many vehicles, each
    // with its own arrival time, and a single sample would hide the spread. Snapshot items come
    // from the database and have no arrival time, so they fall out here.
    private static void RecordDelivered(Outbound message)
    {
        foreach (var item in message.Items)
        {
            switch (item)
            {
                case PositionItem { IngestionTime: { } arrived }:
                    LiveMetrics.RecordDelay(arrived, LiveMetrics.Position);
                    break;
                case AlarmItem { IngestionTime: { } arrived }:
                    LiveMetrics.RecordDelay(arrived, LiveMetrics.Alarm);
                    break;
            }
        }
    }

    private static async Task<string?> ReceiveTextAsync(WebSocket socket, CancellationToken ct)
    {
        var buffer = new byte[4096];
        using var message = new MemoryStream();

        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, ct);
            if (result.MessageType == WebSocketMessageType.Close) return null;

            message.Write(buffer, 0, result.Count);
            if (result.EndOfMessage) return Encoding.UTF8.GetString(message.ToArray());
        }
    }
}
