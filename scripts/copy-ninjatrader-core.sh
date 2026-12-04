#!/usr/bin/env bash
# Copies LiveWire.Core .cs sources next to the NinjaTrader indicator (source of truth sync).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SRC="$ROOT/shared/LiveWire.Core"
DST="$ROOT/indicators/NinjaTrader/LiveWire.Core"

mkdir -p "$DST"
cp -f "$SRC"/*.cs "$DST/"
ls -1 "$DST"
echo "Done. On Windows, copy indicators/NinjaTrader into Documents/NinjaTrader 8/bin/Custom/Indicators/"
