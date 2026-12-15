import { Injectable, OnDestroy, signal } from '@angular/core';
import { environment } from '../../../environments/environment';
import { AlarmItem, Outbound, PositionItem } from './models';

const POSITIONS = 'positions';
const ALARMS = 'alarms';
const ALARM_LIMIT = 50;

// The two read models of ADR-005, projected into two signals. snapshot and delta are handled
// the same way -- the only difference is that the snapshot comes first.
@Injectable({ providedIn: 'root' })
export class LiveFeed implements OnDestroy {
  // Last value wins, keyed by vehicle: this is what conflation means on the client side.
  readonly positions = signal<PositionItem[]>([]);
  // Append-only, newest first.
  readonly alarms = signal<AlarmItem[]>([]);

  private socket?: WebSocket;
  private readonly byVehicle = new Map<string, PositionItem>();
  private readonly seenAlarms = new Set<string>();

  connect(): void {
    if (this.socket) return;

    const socket = new WebSocket(environment.liveDataUrl);
    this.socket = socket;

    socket.onopen = () => {
      socket.send(JSON.stringify({
        type: 'subscribe', id: POSITIONS, what: 'position',
        where: { vehicleIds: environment.vehicleIds }, how: { everyMs: 1000 },
      }));
      // Empty where means the whole fleet for alarms.
      socket.send(JSON.stringify({ type: 'subscribe', id: ALARMS, what: 'alarm', where: {} }));
    };

    socket.onmessage = (event) => this.apply(JSON.parse(event.data) as Outbound);
  }

  private apply(message: Outbound): void {
    if (message.id === POSITIONS) {
      for (const item of message.items as PositionItem[]) {
        this.byVehicle.set(item.vehicleId, item);
      }
      this.positions.set([...this.byVehicle.values()]);
      return;
    }

    if (message.id === ALARMS) {
      // An alarm seen in the snapshot can arrive again as a delta; the key from ADR-005
      // keeps it out of the list twice.
      const fresh = (message.items as AlarmItem[]).filter((item) => {
        // Normalised: the snapshot reads the instant back from Postgres and the delta from
        // the topic, so the same alarm can arrive with two different UTC offsets written.
        const key = `${item.vehicleId}|${new Date(item.measurementTime).toISOString()}|${item.type}`;
        if (this.seenAlarms.has(key)) return false;
        this.seenAlarms.add(key);
        return true;
      });

      if (fresh.length === 0) return;
      // Sorted, not prepended: the snapshot arrives newest first and a delta batch oldest
      // first, so order has to come from the timestamp rather than from arrival.
      // shortcut: the list is capped so a long session does not grow without bound; an alarm
      // history screen with paging is a later task.
      this.alarms.update((current) => [...fresh, ...current]
        .sort((a, b) => Date.parse(b.measurementTime) - Date.parse(a.measurementTime))
        .slice(0, ALARM_LIMIT));
    }
  }

  ngOnDestroy(): void {
    this.socket?.close();
  }
}
