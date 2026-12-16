#!/usr/bin/env bash
# Device simulator: posts a repeatable scenario to the ingest API — a run of normal speeds,
# then one message over the alarm limit. Exits non-zero on the first unexpected response.
set -euo pipefail

INGEST_URL="${INGEST_URL:-http://localhost:8083/api/ingest}"
VEHICLE_ID="${VEHICLE_ID:-veh-00042}"
COUNT="${COUNT:-10}"
INTERVAL_MS="${INTERVAL_MS:-1000}"
ALARM_SPEED="${ALARM_SPEED:-137}"

# Istanbul; each step moves the vehicle a little so the map shows motion.
lat=41.01500
lon=28.97900

# Millisecond precision: the measurements primary key is (vehicle_id, measurement_time), so a
# second-resolution stamp would collapse two messages sent inside the same second.
send() {
  local speed="$1" body status
  body=$(printf '{"vehicleId":"%s","lat":%s,"lon":%s,"speed":%s,"measurementTime":"%s"}' \
    "$VEHICLE_ID" "$lat" "$lon" "$speed" "$(date -u +%Y-%m-%dT%H:%M:%S.%3NZ)")
  status=$(curl -sS -o /dev/null -w '%{http_code}' -X POST "$INGEST_URL" \
    -H 'Content-Type: application/json' --data-binary "$body")
  echo "$status  ${speed} km/h  ($lat, $lon)"
  if [ "$status" != "202" ]; then
    echo "beklenen 202, gelen $status" >&2
    exit 1
  fi
}

interval=$(awk -v ms="$INTERVAL_MS" 'BEGIN { printf "%.3f", ms / 1000 }')

for i in $(seq 1 "$COUNT"); do
  # Deterministic 60-109 km/h so two runs produce the same scenario.
  send $((60 + (i * 7) % 50))
  lat=$(awk -v v="$lat" 'BEGIN { printf "%.5f", v + 0.0008 }')
  lon=$(awk -v v="$lon" 'BEGIN { printf "%.5f", v + 0.0012 }')
  sleep "$interval"
done

send "$ALARM_SPEED"
echo "bitti: $COUNT normal mesaj + 1 alarm mesaji"
