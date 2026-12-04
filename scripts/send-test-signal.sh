#!/usr/bin/env bash
# POST a sample crossover signal to the local LiveWire API (Phase 2).
set -euo pipefail

BASE_URL="${LIVEWIRE_BASE_URL:-http://localhost:5241}"
API_KEY="${LIVEWIRE_API_KEY:-dev-test-key}"

BAR_TIME="$(date -u -v-2M +"%Y-%m-%dT%H:%M:00Z" 2>/dev/null || date -u -d '2 minutes ago' +"%Y-%m-%dT%H:%M:00Z")"
SENT_AT="$(date -u +"%Y-%m-%dT%H:%M:%S.000Z")"

BODY=$(cat <<EOF
{
  "platform": "NinjaTrader",
  "symbol": "ES 03-27",
  "timeframe": "1m",
  "direction": "bullish",
  "price": 6012.25,
  "ema20": 6010.84,
  "ema50": 6010.31,
  "barTimeUtc": "${BAR_TIME}",
  "sentAtUtc": "${SENT_AT}",
  "indicatorVersion": "1.0.0"
}
EOF
)

echo "POST ${BASE_URL}/api/v1/signals"
HTTP_CODE=$(curl -sS -o /tmp/livewire-signal-response.json -w "%{http_code}" \
  -X POST "${BASE_URL}/api/v1/signals" \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: ${API_KEY}" \
  -d "${BODY}")

echo "HTTP ${HTTP_CODE}"
cat /tmp/livewire-signal-response.json
echo
