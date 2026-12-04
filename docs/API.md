# LiveWire API reference

Endpoint details grow as each phase lands. This document starts with the **signal contract** that every indicator must send.

## Signal payload (`POST /api/v1/signals`)

Every indicator sends exactly this JSON. Property names are **camelCase**.

```json
{
  "platform": "NinjaTrader",
  "symbol": "ES 03-27",
  "timeframe": "1m",
  "direction": "bullish",
  "price": 6012.25,
  "ema20": 6010.84,
  "ema50": 6010.31,
  "barTimeUtc": "2026-12-05T14:31:00Z",
  "sentAtUtc": "2026-12-05T14:31:00.412Z",
  "indicatorVersion": "1.0.0"
}
```

### Field rules

| Field | Rule |
|-------|------|
| `platform` | Exactly one of `NinjaTrader`, `Quantower`, `SierraChart` |
| `symbol` | The platform's own instrument name, 1 to 64 characters |
| `timeframe` | Normalised by `TimeframeFormat`: number + unit. Units: `s` `m` `h` `D` `W` `t` (ticks) `v` (volume) `r` (range). Examples: `1m`, `15m`, `500t` |
| `direction` | `bullish` (20 crosses above 50) or `bearish` (20 crosses below 50) |
| `price` | Close of the bar on which the cross was confirmed |
| `ema20`, `ema50` | Values on that same closed bar |
| `barTimeUtc` | The platform's native timestamp of that closed bar, converted to UTC, ISO 8601 with `Z`. Platforms differ on whether a bar's timestamp is its open or close; that is fine because the dedupe key includes the platform. Document which each one uses when the indicator is built. |
| `sentAtUtc` | When the indicator sent the request |
| `indicatorVersion` | Semver string of the indicator build |

### Authentication

Indicator endpoints require header:

```http
X-Api-Key: <shared secret>
```

### Dedupe key (server-computed)

Never trusted from the client. Computed as:

```text
lower(platform) | symbol | timeframe | barTimeUtc (to the second) | direction
```

Unique index in the database. A second `POST` with the same key changes nothing and triggers no Discord message.

### Expected responses (Phase 2+)

| Status | Meaning |
|--------|---------|
| `201` | New signal stored |
| `200` | Duplicate; body `{"duplicate":true}` |
| `400` | Validation failure (problem details) |
| `401` | Wrong or missing API key |

## Other endpoints

Documented as they are implemented:

- Phase 2: `POST /api/v1/signals`
- Phase 3: Discord admin endpoints
- Phase 4: dashboard, admin config, SignalR hub `/hubs/signals`
