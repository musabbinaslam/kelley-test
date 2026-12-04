# LiveWire architecture

Speak-from notes for the evaluation. Each phase appends a short section describing what was built and why.

## NuGet / dependency justifications

Packages are listed here as they are introduced. Allowed without discussion: EF Core SQLite, xUnit, the SignalR client script.

| Package | Why |
|---------|-----|
| xUnit (+ Microsoft.NET.Test.Sdk, runners) | Spec-required unit / integration tests |
| Microsoft.AspNetCore.Mvc.Testing | `WebApplicationFactory` for LiveWire.Web.Tests (pinned to 10.0.x for net10.0) |

`LiveWire.Core` has **no** NuGet packages (NinjaTrader source-compile constraint).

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
