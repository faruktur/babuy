using System.Collections.Concurrent;
using System.Threading.Channels;

namespace LiveData.Features;

// One client subscription. Holding back events until the snapshot has gone out and holding
// them for a conflation window are the same job -- collect, then send -- so there is one
// pending store, not two.
public sealed class Subscription(
    string id,
    string what,
    HashSet<string> vehicleIds,
    ChannelWriter<Outbound> outbound)
{
    public const string Position = "position";
    public const string Alarm = "alarm";

    private readonly Lock gate = new();
    // Last value wins: a second measurement for the same vehicle replaces the first, which
    // is what conflation means here. Nothing is lost -- the older value was already stale.
    private readonly Dictionary<string, PositionItem> pendingPositions = [];
    // Append-only: a missed alarm never comes back, so none may be overwritten.
    private readonly List<AlarmItem> pendingAlarms = [];

    private bool live;
    private long seq;

    public string What => what;

    // An empty vehicle list means the whole fleet.
    public bool Matches(string eventWhat, string vehicleId) =>
        what == eventWhat && (vehicleIds.Count == 0 || vehicleIds.Contains(vehicleId));

    public void Offer(PositionItem item)
    {
        lock (gate)
        {
            // The replaced measurement is never sent, so it never reaches the latency
            // histogram either; counting it here is what keeps that histogram honest.
            if (pendingPositions.ContainsKey(item.VehicleId)) LiveMetrics.CountDroppedPosition();

            pendingPositions[item.VehicleId] = item;
        }
    }

    public void Offer(AlarmItem item)
    {
        lock (gate) pendingAlarms.Add(item);
    }

    // The snapshot is queued before live is set, so an event that arrives in between stays
    // pending and goes out right after it, in order, on the one writer this channel feeds.
    public void GoLive(IReadOnlyList<object> snapshot)
    {
        outbound.TryWrite(new Outbound("snapshot", id, snapshot));
        lock (gate) live = true;
        Flush();
    }

    // Called by the position timer every everyMs, by the alarm feed on arrival, and once
    // right after the snapshot. A no-op until the snapshot has been queued.
    public void Flush()
    {
        Outbound message;

        lock (gate)
        {
            if (!live) return;

            if (what == Position)
            {
                if (pendingPositions.Count == 0) return;
                message = new Outbound("delta", id, [.. pendingPositions.Values]);
                pendingPositions.Clear();
            }
            else
            {
                if (pendingAlarms.Count == 0) return;
                message = new Outbound("delta", id, [.. pendingAlarms], ++seq);
                pendingAlarms.Clear();
            }
        }

        outbound.TryWrite(message);
    }
}

// Every subscription of every open connection. The feeds publish here; matching happens in
// memory, next to the subscription, which is why no routing bus is needed.
public sealed class SubscriptionRegistry
{
    private readonly ConcurrentDictionary<Subscription, byte> subscriptions = new();

    public void Add(Subscription subscription) => subscriptions[subscription] = 0;

    public void Remove(Subscription subscription) => subscriptions.TryRemove(subscription, out _);

    public void Publish(PositionItem item)
    {
        foreach (var subscription in subscriptions.Keys)
            if (subscription.Matches(Subscription.Position, item.VehicleId))
                subscription.Offer(item);
    }

    public void Publish(AlarmItem item)
    {
        foreach (var subscription in subscriptions.Keys)
            if (subscription.Matches(Subscription.Alarm, item.VehicleId))
            {
                subscription.Offer(item);
                // No window: an alarm goes out as it arrives.
                subscription.Flush();
            }
    }
}
