# Demo checklist

Screen recording must show all seven items. Tick each before cutting the video.

## Must show

| # | Scene | How |
|---|--------|-----|
| 1 | All three indicators on their platforms | NT Playback + Quantower chart + Sierra 1m/tick replay with LiveWire EMA Cross visible (plots + arrows) |
| 2 | Confirmed crossover on the web dashboard | Dashboard open; bar close → row appears **without refresh** (SignalR) |
| 3 | Discord embed generated | Matching embed in the test channel (direction, symbol, timeframe, price) |
| 4 | Website appearance from admin | `/admin` → Website colours/title → Save → open dashboard updates live |
| 5 | NinjaTrader appearance from admin | `/admin` → NinjaTrader colours → Save → chart updates within ~30s poll |
| 6 | Discord embed updated via backend | Admin resync (or Discord resync API) → same message **PATCHed** in place |
| 7 | Installer working | MSI install (at least one platform) and/or uninstall leaving no LiveWire files |

## Spoken explanations (from `docs/ARCHITECTURE.md`)

Prepare short answers for:

1. **Architecture** — indicators → `LiveWire.Core` payload → ASP.NET ingest → SQLite; fan-out to SignalR dashboard + Discord worker; NT remote config poller.
2. **Duplicate prevention** — bar-close only (no forming bar); client last-sent guard; server unique `DedupeKey` (`platform|symbol|timeframe|barTimeUtc|direction`).
3. **Remote configuration** — admin saves versioned JSON; NT `ConfigPoller` background thread; apply on chart thread (`OnBarUpdate` + `Dispatcher.InvokeAsync` / `ForceRefresh`).

## Suggested recording order

1. Start `LiveWire.Web` with secrets; open `/` and Discord channel.
2. Run Playback / live on one platform → dashboard + Discord (#2, #3).
3. Admin website colours (#4); NT colours (#5).
4. Resync an existing signal (#6).
5. Show the other two platforms briefly (#1).
6. Run or show the MSI (#7).

## Honest cuts (see README)

- **Not demoed:** optional `POST /api/v1/status` heartbeat (deferred).
- **Still required:** dedupe, bar-close confirmation, live-only send — never cut.
