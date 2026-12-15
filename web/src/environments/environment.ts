// Two addresses: HTTP goes through the gateway, the live socket goes straight to live-data
// (ADR-006). vehicleIds is needed because live-data rejects a position subscribe with no
// filter (ADR-005).
export const environment = {
  gatewayUrl: 'http://localhost:8083',
  liveDataUrl: 'ws://localhost:8082/live',
  vehicleIds: ['veh-00042'],
};
