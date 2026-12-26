// The live socket goes straight to live-data (ADR-006). vehicleIds is needed because
// live-data rejects a position subscribe with no filter (ADR-005).
// The host comes from the page itself, so one build works from any machine that can open it.
export const environment = {
  liveDataUrl: `ws://${location.hostname}:8082/live`,
  vehicleIds: ['veh-00042'],
};
