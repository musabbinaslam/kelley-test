# LiveWire architecture

Speak-from notes for the evaluation. Each phase appends a short section describing what was built and why.

## NuGet / dependency justifications

Packages are listed here as they are introduced. Allowed without discussion: EF Core SQLite, xUnit, the SignalR client script.

| Package | Why |
|---------|-----|
| xUnit (+ Microsoft.NET.Test.Sdk, runners) | Spec-required unit / integration tests |
| Microsoft.AspNetCore.Mvc.Testing | `WebApplicationFactory` for LiveWire.Web.Tests (pinned to 10.0.x for net10.0) |
| Microsoft.EntityFrameworkCore.Sqlite | Spec-required SQLite store for signals / config |
| Microsoft.EntityFrameworkCore.Design | EF migrations tooling only (`PrivateAssets=all`) |

`LiveWire.Core` has **no** NuGet packages (NinjaTrader source-compile constraint).

Note: restore may warn about transitive `SQLitePCLRaw.lib.e_sqlite3` / Design-only PKCS packages (NU190x). Tracked as upstream EF Core transitive advisories; no extra packages added to “fix” them.

---

## Phase 0 — Scaffold

**What**

- Solution `LiveWire.sln` at repo root with four projects:
  - `shared/LiveWire.Core` — `netstandard2.0`, C# 7.3 language version
  - `shared/LiveWire.Core.Tests` — `net10.0` xUnit smoke test
  - `server/LiveWire.Web` — ASP.NET Core empty host on `net10.0`
  - `server/LiveWire.Web.Tests` — xUnit + `WebApplicationFactory` smoke test
- Docs stubs: `SPEC.md`, `API.md` (signal contract), this file, `PROGRESS.md`, `DEMO-CHECKLIST.md`
- Dual scripts (`.ps1` + `.sh`) for Mac Phases 0–4 vs Windows later
- Placeholder folders for indicators and the WiX installer (not built on Mac)

**Why these targets**

- **netstandard2.0 + C# 7.3** for Core: NinjaTrader 8 compiles indicator source against .NET Framework 4.8. Same `.cs` files must copy into the NinjaScript tree without modern language features or extra assemblies.
- **net10.0** for the web app and tests: current LTS SDK on the Mac; matches the take-home expectation.
- **Mac vs Windows split**: Phases 0–4 must build and test with the `dotnet` CLI on macOS. Phases 5–8 (NinjaTrader, Quantower, Sierra Chart, WiX) run only on the Windows PC. Indicator/installer source may appear early but stays marked unverified until Windows testing.
- **Dual scripts**: amended process rule — provide `.sh` next to `.ps1` for anything used in Phases 0–4.
- **No nested `livewire-ema/` folder**: workspace root *is* the repo root.

**Not in Phase 0**

Detection logic, FlatJson, EF/SQLite, Discord, SignalR, real ingest, platform VERIFY work.

---

## Phase 1 — Shared core (`LiveWire.Core`)

**What**

Platform-independent C# (`netstandard2.0`, C# 7.3, **zero NuGet packages**):

| Type | Role |
|------|------|
| `CrossoverDetector` | Pure bar-close cross rules + 50-bar warm-up |
| `SignalPayload` | Ten-field wire DTO |
| `TimeframeFormat` | `1m` / `500t`-style normalisation |
| `FlatJson` | Hand-rolled serialize + flat-object parse (no System.Text.Json) |
| `IHttpPoster` / `HttpWebRequestPoster` | HTTP seam; default uses `HttpWebRequest` (System.dll) |
| `SignalSender` | Bounded queue (100), background drain, 5s timeout, retries 2s/5s/15s, never throws on enqueue |
| `ConfigPoller` | Background GET, last-good memory + file cache, field-by-field validated `NinjaTraderAppearanceConfig` |

**Why these choices (speak-from notes)**

- **One detector for all platforms** — the evaluation grades identical bar-close rules; a pure function is trivial to unit-test and copy into NinjaScript.
- **FlatJson instead of System.Text.Json** — NinjaTrader compiles our `.cs` sources in-process; extra framework assemblies are risky. Ten fields do not need a full serializer.
- **HttpWebRequest by default** — lives in System.dll. Switching to `HttpClient` is only allowed after VERIFY that `System.Net.Http` is already a NinjaTrader default reference (deferred to Phase 5 on Windows).
- **Background queue / poller** — chart threads must never block on network; failures log and retry, then drop.
- **Config poller never touches charts** — it only stores a snapshot; NinjaTrader applies brushes on the UI thread in Phase 5.
- **Invalid config fields rejected individually** — a bad hex must not wipe a good thickness; previous value kept.

**Tests:** 44 xUnit cases covering cross up/down, touch, equals, flat, warm-up; JSON escaping / invariant numbers / malformed input; sender headers + retry; poller cache / last-good / validation.

---

## Phase 2 — Backend ingest

**What**

- EF Core SQLite model: `Signal` (unique `DedupeKey`), `IndicatorStatus`, `ConfigEntry` (seeded defaults), `DiscordSecret` (placeholder for Phase 3).
- `POST /api/v1/signals` with constant-time `X-Api-Key`, camelCase JSON body (Content-Type ignored), validation, insert-or-duplicate, staleness → `DiscordStatus` Pending vs SkippedStale.
- `scripts/send-test-signal.sh` + `.ps1` for manual verify.
- Integration tests via `WebApplicationFactory` + per-test temp SQLite file.

**Why these choices (speak-from notes)**

- **Unique index is the dedupe** — never check-then-insert. Two concurrent POSTs with the same key: one wins, the other hits SQLite constraint 19 / extended 2067 and returns `200 {"duplicate":true}`. That is how the design stays race-safe.
- **Dedupe key is server-only** — `lower(platform)|symbol|timeframe|barTimeUtc(to the second)|direction`. Clients cannot forge uniqueness.
- **Staleness guard** — if `barTimeUtc` is older than `StaleSignalMinutes` (default 10), the row is still stored (history / audit) but Discord is marked `SkippedStale` so a bad historical replay cannot spam the channel. Phase 3 will only enqueue jobs for `Pending`.
- **Lenient Content-Type** — Sierra Chart may POST without `application/json`; we deserialize the body anyway.
- **Relative SQLite path → content root** — `Data/livewire.db` is resolved against the web project folder, not process cwd, so `dotnet run` and tests behave the same.

---

## Phase 3 — Discord

**What**

- `DiscordWebhookStore` — webhook URL encrypted with ASP.NET Core Data Protection; GET only returns `{ configured: true|false }`.
- `DiscordEmbedBuilder` — hex colours → Discord integer colours; field visibility from `ConfigEntry` key `discord`.
- `DiscordJobQueue` (`Channel<T>`) + `DiscordSenderService` background worker: POST `?wait=true`, save `DiscordMessageId`, PATCH on resync, retry backoff + honour 429 `Retry-After`.
- Ingest enqueues `SendSignal` only for non-stale, non-duplicate creates — never calls Discord inside the HTTP request.
- Minimal cookie admin auth (`POST /api/v1/admin/login`, 8h cookie, rate-limited) so Discord admin APIs work before the Phase 4 Razor UI.
- Admin: `PUT/GET …/discord/webhook`, `POST …/discord/test`, `POST …/discord/signals/{id}/resync`.
- `scripts/hash-admin-password.sh` / `.ps1` for `Admin:PasswordHash`.

**Why (speak-from notes)**

- **Edit in place, never delete+repost** — resync PATCHes `{webhook}/messages/{id}` using the stored message id. That is the “update without creating a duplicate” requirement.
- **Background Channel** — Discord latency/429s must not block indicator POSTs; the API returns 201 and the worker catches up.
- **Stale / disabled** — stale bars never enqueue; if embed config `enabled=false`, the worker leaves Pending signals alone (still stored for the dashboard).
- **Secrets** — webhook ciphertext in SQLite; plaintext only in memory when sending. Admin password is a PasswordHasher hash in user-secrets/env.

---

## Phase 4 — Dashboard and admin UI

**What**

- Public Razor dashboard at `/` — initial data from `GET /api/v1/dashboard`, live updates over SignalR hub `/hubs/signals` (`signalReceived`, `statusUpdated`, `dashboardConfigChanged`), 5s polling fallback if the hub drops.
- Admin Razor pages at `/admin/login` and `/admin` — three separate forms (Website, NinjaTrader, Discord) with antiforgery, colour pickers, cheap website live preview, recent-signals resync buttons.
- APIs: `GET/PUT /api/v1/admin/config/{name}`, `GET /api/v1/config/ninjatrader` (API key).
- Ingest broadcasts SignalR events after a new signal is stored.
- Plain CSS + vanilla JS; DOM updates use `textContent` / `createElement` only (never `innerHTML`).

**Why (speak-from notes)**

- **SignalR + polling fallback** — demo requirement is “appears without refresh”; polling keeps the dashboard honest if WebSockets fail on a locked-down network.
- **Config change pushes `dashboardConfigChanged`** — admin saves title/colours and every open dashboard updates CSS variables live with no reload and no recompile.
- **Three separate Save buttons** — matches the brief’s three remote-config surfaces and keeps antiforgery forms simple (no SPA).
- **NinjaTrader config version** — `ConfigEntry.Version` is what the indicator poller compares; JSON body is validated field-by-field via `NinjaTraderAppearanceConfig`.

---

## Phase 5 — NinjaTrader indicator (UNVERIFIED on Windows)

**What**

- [`indicators/NinjaTrader/LiveWireEmaCross.cs`](indicators/NinjaTrader/LiveWireEmaCross.cs) — EMA 20/50 plots, bar-close arrows, live-only HTTP via `SignalSender`, remote appearance via `ConfigPoller`.
- [`scripts/copy-ninjatrader-core.ps1`](scripts/copy-ninjatrader-core.ps1) / `.sh` — copies `shared/LiveWire.Core/*.cs` beside the indicator so NinjaTrader compiles sources in-process (no DLL reference).

**VERIFY (docs consulted; confirm on machine)**

| Topic | Source | Conclusion used in code |
|-------|--------|-------------------------|
| `Draw.ArrowUp` / `ArrowDown` | NT help `draw_arrowup.htm` | `(this, tag, isAutoScale, barsAgo, y, brush)` |
| Live vs historical | NT help `state.htm` | Send only when `State == State.Realtime` |
| Playback | NT Playback + community | Replay drives `State.Realtime` — **confirm on your Playback run** |
| Time zone | `application_timezoneinfo.htm` | `Core.Globals.GeneralOptions.TimeZoneInfo` → UTC |
| UI refresh | multi-threading help | `ChartControl.Dispatcher.InvokeAsync` + `ForceRefresh()` |
| Brushes | working_with_brushes | Custom `SolidColorBrush` must `Freeze()` |
| HTTP stack | Spec default | `HttpWebRequest` until `System.Net.Http` verified in NT refs |

**Speak-from: remote config**

Poller thread only updates a snapshot. `OnBarUpdate` reads version, applies `Plots` brushes/widths, then `InvokeAsync(ForceRefresh)` so colours change within the poll interval even on a quiet chart.

---

## Phase 6 — Quantower indicator (UNVERIFIED on Windows)

**What**

- [`indicators/Quantower/LiveWireEmaCross/LiveWireEmaCross.cs`](indicators/Quantower/LiveWireEmaCross/LiveWireEmaCross.cs) — EMA 20/50 lines, `SetMarker` arrows, live-only HTTP via `SignalSender`. **No** remote appearance / `ConfigPoller` (spec).
- [`LiveWireEmaCross.csproj.template`](indicators/Quantower/LiveWireEmaCross/LiveWireEmaCross.csproj.template) — placeholders only; real `.csproj` must come from the Quantower Algo Indicator template (HintPath / OutputPath / TFM).

**VERIFY (docs consulted; confirm on machine)**

| Topic | Source | Conclusion used in code |
|-------|--------|-------------------------|
| `OnUpdate` reasons | Quantower SMA example | `HistoricalBar` = load; `NewTick` = realtime ticks; `NewBar` = new bar start |
| Bar-close offsets | Inferred from reason semantics | Hist: closed@0; NewBar: closed@1 — **must confirm** |
| Markers | Using markers help | `LinesSeries[0].SetMarker(offset, IndicatorLineMarker…)` |
| Built-in EMA | Built-in indicators help | `Core.Indicators.BuiltIn.EMA` + `AddIndicator` |
| Timeframe | `HistoryAggregationTime.Period` | Map `BasePeriod` + multiplier via `TimeframeFormat` |
| HTTP | Spec / Core | `HttpWebRequestPoster` + background `SignalSender` |
| `.csproj` | Spec | Do not invent install paths — merge generated template |

**Speak-from: live-only**

Cross evaluation never runs on `NewTick` (forming bar). HTTP enqueue runs only on `UpdateReason.NewBar`, so chart reload (`HistoricalBar`) draws markers without posting.

---

## Phase 7 — Sierra Chart study (UNVERIFIED on Windows)

**What**

- [`indicators/SierraChart/LiveWireEmaCross.cpp`](indicators/SierraChart/LiveWireEmaCross.cpp) — ACSIL study `scsf_LiveWireEmaCross`, manual loop, EMA 20/50 + arrow subgraphs, async `MakeHTTPPOSTRequest`.
- [`indicators/SierraChart/build.ps1`](indicators/SierraChart/build.ps1) — MSVC Release x64 → `<SierraDir>\Data\LiveWireEmaCross_64.dll` (default `C:\SierraChart`).

Native C++ cannot reference `LiveWire.Core`; crossover rules and JSON escaping are duplicated to match the wire contract.

**VERIFY (docs consulted; confirm on machine headers)**

| Topic | Source | Conclusion used in code |
|-------|--------|-------------------------|
| Manual loop | ACS arrays/looping | `AutoLoop = 0`; `UpdateStartIndex` … `ArraySize - 1` |
| Closed bar | Spec + GetBarHasClosedStatus docs | Never evaluate `ArraySize - 1`; crosses on `i <= ArraySize - 2` |
| Live-only send | Spec + IsFullRecalculation / ChartIsDownloadingHistoricalData | Send only when not full recalc, not downloading, `i == ArraySize - 2` |
| EMA | ACSIL functions | `sc.ExponentialMovAvg(SC_LAST, subgraph, index, length)` |
| Arrows | sc.Subgraph DrawStyle | `DRAWSTYLE_ARROW_UP` / `_DOWN`, `DrawZeros = false` |
| UTC | ConvertDateTimeFromChartTimeZone | Chart TZ → `TIMEZONE_UTC` then ISO `Z` |
| HTTP | MakeHTTPPOSTRequest | JSON body + `Content-Type` + `X-Api-Key` (confirm ingest; WinHTTP fallback if mangled) |
| Persistence | GetPersistentSCDateTime | Last sent bar UTC for client dedupe |

**Speak-from: efficiency**

Tick charts re-enter often. Manual looping only recomputes from `UpdateStartIndex`, so live ticks touch the last one or two bars instead of the whole history.

---

## Phase 8 — Windows installer (UNVERIFIED on Windows)

**What**

- [`installer/LiveWire.Installer/`](installer/LiveWire.Installer/) — WiX **5.0.2** SDK-style `.wixproj`, per-user `Package`, three features (NT zip / Quantower folder / Sierra DLL).
- [`scripts/build-installer.ps1`](scripts/build-installer.ps1) — stages `payload\`, builds MSI → `dist\LiveWireEmaCross.msi`.
- Custom `PlatformsDlg`: checkbox + path + Browse per platform; empty selection exits without error.

**Speak-from choices**

- **Per-user + HKCU key paths** — profile installs need registry keypaths and `RemoveFolder` for MSI validation; never elevate.
- **NinjaTrader = zip only** — Spec forbids writing into NT compiled assemblies; Import stays a manual platform step (called out on FinishedDlg + INSTALL.txt).
- **Property-driven directories** — `SIERRADIR` / `QTDIR` are both Property and Directory Ids so Browse/msiexec paths redirect components without custom actions.
- **Command-line wins detection** — AppSearch fills `*_FOUND`; `SetProperty` copies into `NTDIR`/`SIERRADIR`/`QTDIR` only when unset.
- **Not in `LiveWire.sln`** — WiX restore/build is Windows-only; Mac `dotnet build` of the main solution stays green.

**VERIFY on machine**

| Topic | Confirm |
|-------|---------|
| `WixToolset.Sdk/5.0.2` restores | Or pin an older major if required |
| Quantower drop path `Settings\Scripts\Indicators` | Match your install |
| Feature `Condition Level` + checkbox properties | Features follow dialog |
| BrowseDlg `SetTargetPath` | Paths update PathEdit |
| Files-in-use when Sierra is open | MSI prompt |
| Uninstall | Only LiveWire files removed |

---

## Phase 9 — Finish

**What**

- Full [README.md](../README.md) setup guide (Mac API + Windows indicators/MSI).
- [docs/schema.sql](schema.sql) — SQLite DDL matching EF `InitialCreate`.
- [docs/DEMO-CHECKLIST.md](DEMO-CHECKLIST.md) — seven recording scenes + speak-from prompts.
- [scripts/publish-dist.sh](../scripts/publish-dist.sh) / [.ps1](../scripts/publish-dist.ps1) — test, publish `LiveWire.Web` into `dist/`, copy schema/checklist; Windows `-IncludeInstaller` builds the MSI.

**Deferred (documented in README)**

- Optional indicator **heartbeat** endpoint (`POST /api/v1/status`) — not required for the demo path; status rows still update on accepted signals.

**Kept under pressure**

- Server dedupe unique index, bar-close confirmation in every indicator, live-only HTTP (no send on history / full recalc).
