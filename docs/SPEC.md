# LiveWire EMA Crossover Ecosystem: Build Specification

You are the coding agent for a take-home technical evaluation. I am the developer who must submit, demo, and verbally explain everything you write. Read this whole file before writing any code.

## 1. What we are building

A small trading-software ecosystem that proves one signal can flow end to end:

- Three chart indicators (NinjaTrader 8, Quantower, Sierra Chart) plot a 20-period and a 50-period EMA and detect when they cross.
- Each confirmed crossover is sent as JSON over HTTP POST to one central ASP.NET Core API.
- The API validates, dedupes and stores the signal in SQLite, pushes it to a public dashboard, and posts a Discord webhook embed.
- A password-protected admin panel remotely configures three things: the dashboard, the NinjaTrader indicator's appearance, and the Discord embed.
- A Windows Installer (.msi) deploys the indicator files.

This is a functional proof of concept, not a commercial product. Prefer the simplest design that satisfies each requirement. Do not add features that are not in this file.

## 2. Rules for how you work

- Work one phase at a time (section 12). Stop at the end of each phase, tell me how to verify it, and wait for me to say continue.
- Never invent platform APIs. NinjaScript, the Quantower API and Sierra Chart ACSIL are niche; your memory of them is unreliable. Every item in this file marked VERIFY must be checked against the sources in section 13 or against the real headers and sample files on my machine before you rely on it. If you cannot verify something, say so and ask me.
- Tell me when a step is manual. You cannot compile inside NinjaTrader, click through Visual Studio templates, or run market replay. When one of those is needed, give me exact click-by-click steps and wait for the result.
- I must be able to explain every line. Write plain, readable code with comments that explain why, not what. No clever abstractions. After each phase, add a short section to docs/ARCHITECTURE.md describing what was built and the reasoning.
- Small commits with real messages. The git history is a graded deliverable. Commit after each working step. Never commit secrets, the SQLite database file, or build output.
- No unnecessary dependencies. Each NuGet package or library needs a one-line justification in docs/ARCHITECTURE.md. Allowed without discussion: EF Core SQLite, xUnit, the SignalR client script.
- **Dev machines (amended):** Phases 0–4 build and test on macOS with the `dotnet` CLI. Phases 5–8 (indicators, WiX) run on Windows only. For scripts used in Phases 0–4, provide a `.sh` version next to the `.ps1` version. Windows-only paths/scripts apply to indicators and installer.

## 3. Repository layout

Repo root is the workspace (no nested `livewire-ema/` folder):

```
  README.md
  .gitignore
  LiveWire.sln
  docs/
    SPEC.md
    ARCHITECTURE.md
    API.md
    PROGRESS.md
    DEMO-CHECKLIST.md
  shared/
    LiveWire.Core/
    LiveWire.Core.Tests/
  indicators/
    NinjaTrader/
    Quantower/
    SierraChart/
  server/
    LiveWire.Web/
    LiveWire.Web.Tests/
  installer/
    LiveWire.Installer/
  scripts/
  dist/                         git-ignored
```

## 4. The signal contract

See [API.md](API.md). Every indicator sends the camelCase JSON payload documented there. Dedupe key (server-computed):

```text
lower(platform) | symbol | timeframe | barTimeUtc (to the second) | direction
```

## 5. Signal rules shared by all three indicators

1. **Bar-close confirmation.** Evaluate only on a fully closed bar `c` against the closed bar before it `p`:
   - bullish: `ema20[p] <= ema50[p]` and `ema20[c] > ema50[c]`
   - bearish: `ema20[p] >= ema50[p]` and `ema20[c] < ema50[c]`
   - The forming bar is never evaluated (no repaint).
2. **Warm-up.** No signals until at least 50 bars exist.
3. **Draw on history, send only live.** Arrows for historical crosses; HTTP only for bars that close while receiving real-time (or replay) data. Reload sends nothing.
4. **Duplicate guard on the client.** Remember `barTimeUtc` of the last signal sent; never send the same or an older bar again.
5. **No blocking.** No network call on the chart/market-data thread.
6. **No unnecessary processing.** Process only new bars.

Put rule 1 in `CrossoverDetector` (pure function) and unit-test it.

## 6–11. Shared library, platforms, web app, installer

Full requirements remain as in the evaluation brief: LiveWire.Core (netstandard2.0, no NuGet, FlatJson, SignalSender, ConfigPoller); NinjaTrader / Quantower / Sierra Chart indicators; ASP.NET Core API + dashboard + admin + Discord; WiX MSI. Platform paths are supplied at the start of Phase 5.

## 12. Build phases

Stop after each phase and give verification steps.

| Phase | Goal | Verify |
|-------|------|--------|
| 0 | Scaffold | `dotnet build` passes |
| 1 | Shared core | `dotnet test` green |
| 2 | Backend ingest | Same signal twice → 201 then 200, one row |
| 3 | Discord | Embed appears; resync PATCHes in place |
| 4 | Dashboard + admin | Live SignalR update; admin changes dashboard live |
| 5 | NinjaTrader | Playback: one signal per cross; remote colours |
| 6 | Quantower | Arrows; one signal per cross; none on reload |
| 7 | Sierra Chart | 1m + tick replay; no send on full recalc |
| 8 | Installer | Install / partial / uninstall |
| 9 | Finish | README, schema.sql, DEMO-CHECKLIST, dist/ |

If time runs short, cut in this order (document in README): installer custom dialog, heartbeat endpoint, live preview in admin. **Never** cut dedupe, bar-close confirmation, or the live-only rule.

## 13. Sources to check before relying on a platform API

- NinjaTrader: https://docs.ninjatrader.com/ninjascript/ and built-in indicators under `Documents\NinjaTrader 8\bin\Custom\Indicators`
- Quantower: https://api.quantower.com/docs/ and https://help.quantower.com/quantower-algo/simple-indicator
- Sierra Chart: `sierrachart.h` and ACS_Source examples; ACSIL docs on sierrachart.com
- Discord: https://docs.discord.com/developers/resources/webhook
- WiX: https://docs.firegiant.com/wix/

## 14. Demo checklist

See [DEMO-CHECKLIST.md](DEMO-CHECKLIST.md).

## 15. Machine notes (this engagement)

- Mac: Phases 0–4.
- Windows PC: VS 2022 Community (.NET desktop + C++ workloads); NinjaTrader 8, Quantower, Sierra Chart — paths at Phase 5.
- .NET SDK: 10.x LTS.
