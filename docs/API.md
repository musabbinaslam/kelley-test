# LiveWire API reference

Endpoint details grow as each phase lands.

## Authentication (indicator endpoints)

```http
X-Api-Key: <shared secret>
```

Compared in constant time to `LiveWire:ApiKey` (user-secrets / environment). Missing or wrong → **401** problem details.

## Signal payload (`POST /api/v1/signals`)

Every indicator sends exactly this JSON. Property names are **camelCase**. Content-Type may be anything; the body must still be JSON.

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
| `price` | Close of the bar on which the cross was confirmed (finite, &gt; 0) |
| `ema20`, `ema50` | Values on that same closed bar (finite) |
| `barTimeUtc` | Closed-bar timestamp as UTC ISO 8601 with `Z`. Must not be more than 5 minutes in the future |
| `sentAtUtc` | When the indicator sent the request |
| `indicatorVersion` | Semver string of the indicator build |

### Dedupe key (server-computed)

```text
lower(platform) | symbol | timeframe | barTimeUtc (to the second) | direction
```

Unique index in SQLite. A second `POST` with the same key changes nothing and will not notify Discord.

### Responses

| Status | Body | Meaning |
|--------|------|---------|
| `201` | `{ "id", "dedupeKey", "discordStatus" }` | New signal stored. `discordStatus` is `Pending` or `SkippedStale` |
| `200` | `{ "duplicate": true }` | Same dedupe key already stored |
| `400` | Problem details / validation problem | Invalid payload |
| `401` | Problem details | Wrong or missing API key |

### Example (curl)

```bash
export LIVEWIRE_API_KEY=dev-test-key
./scripts/send-test-signal.sh
# second call → HTTP 200 {"duplicate":true}
```

### Staleness

If `barTimeUtc` is older than `LiveWire:StaleSignalMinutes` (default 10), the signal is stored with `discordStatus: "SkippedStale"` and Phase 3 will not post Discord for it.

## Admin auth (Phase 3)

```http
POST /api/v1/admin/login
Content-Type: application/json

{ "username": "admin", "password": "..." }
```

Sets an 8-hour cookie. Rate-limited. Generate `Admin:PasswordHash` with `./scripts/hash-admin-password.sh <password>`.

```http
POST /api/v1/admin/logout
```

## Discord admin (cookie required)

| Method | Path | Purpose |
|--------|------|---------|
| `GET` | `/api/v1/admin/discord/webhook` | `{ "configured": true\|false }` — never returns the URL |
| `PUT` | `/api/v1/admin/discord/webhook` | `{ "webhookUrl": "https://discord.com/api/webhooks/..." }` |
| `POST` | `/api/v1/admin/discord/test` | Queue a test embed |
| `POST` | `/api/v1/admin/discord/signals/{id}/resync` | PATCH the existing Discord message in place |

## Public dashboard

| Method | Path | Purpose |
|--------|------|---------|
| `GET` | `/api/v1/dashboard` | Config, statuses, latest-per-platform, recent history |
| SignalR | `/hubs/signals` | `signalReceived`, `statusUpdated`, `dashboardConfigChanged` |

| Method | Path | Auth | Purpose |
|--------|------|------|---------|
| `GET` | `/api/v1/config/ninjatrader` | `X-Api-Key` | Flat appearance JSON + `version` + `pollSeconds` |
| `GET/PUT` | `/api/v1/admin/config/{name}` | Cookie admin | `name` = `dashboard` \| `ninjatrader` \| `discord` |

UI pages: `/` (dashboard), `/admin/login`, `/admin`.
