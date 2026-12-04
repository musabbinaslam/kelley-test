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
