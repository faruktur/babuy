// Field for field what live-data sends on the wire.
export interface PositionItem {
  vehicleId: string;
  lat: number;
  lon: number;
  speed: number;
  measurementTime: string;
}

export interface AlarmItem {
  vehicleId: string;
  measurementTime: string;
  type: string;
  value: number;
  threshold: number;
  lat: number;
  lon: number;
}

// snapshot or delta; both carry items for one subscription id.
export interface Outbound {
  type: 'snapshot' | 'delta';
  id: string;
  items: PositionItem[] | AlarmItem[];
  seq?: number;
}
