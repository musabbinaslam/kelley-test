# Progress log

Daily entries for Discord updates. Newest first.

---

## 2026-12-08 (Phase 6 Quantower VERIFY)

**Completed today**

- Quantower Algo project builds to `C:\Quantower\Settings\Scripts\Indicators\LiveWireEmaCross\LiveWireEmaCross.dll` (`dotnet build -c Release`, net10.0-windows, BusinessLayer v1.147.14).
- Chart: ETH/BTC 1m — EMA plots + markers; live cross POSTed to API.
- Dashboard shows **Quantower · ETH/BTC** status + bearish crossover @ 2026-12-08T11:52:00Z alongside NinjaTrader.
- Discord send/resync already verified earlier; NT Phase 5 previously verified.

**In progress**

- Sierra Chart (Phase 7) + WiX MSI with real binaries (Phase 8) + demo recording.

**Blockers**

- Sierra Chart / VS C++ build not started on this laptop yet.

**Next**

- Install/build Sierra ACSIL study, or export NT zip and assemble MSI once Sierra+QT DLLs exist.

---

## 2026-12-07 (Phase 5 Windows VERIFY)

**Completed today**

- NinjaTrader 8 installed on spare Windows laptop; .NET 10.0.404 SDK; `dotnet test` 65/65 green.
- Fixed OneDrive Documents path for Custom Indicators; indicator compiles and plots EMA 20/50 + arrows.
- Playback (MNQ DEC26 1m): live Realtime crosses POST to API; dashboard shows MNQ rows; re-play correctly dedupes.
- Admin → NinjaTrader colours apply on chart (purple/yellow observed) via ConfigPoller.
- Note: Playback bar times often mark `stale=True` vs wall clock (Discord skipped; rows still stored). PS 5.1 needed `-SkipHttpErrorCheck` removed from `send-test-signal.ps1`.

**In progress**

- Phases 6–8 still unverified (Quantower, Sierra, WiX MSI with real binaries).
- Discord webhook not configured yet on this machine (needed for demo scenes 3 & 6).

**Blockers**

- Quantower / Sierra Chart / VS C++ not confirmed installed on the laptop yet.

**Next**

- Configure Discord test webhook in admin, or start Phase 6 Quantower if installed.

---

## 2026-12-05 (Phase 9)

**Completed today**

- Full README setup guide; `docs/schema.sql`; polished DEMO-CHECKLIST; `publish-dist.sh` / `.ps1` filling `dist/`.
- Documented deferred heartbeat endpoint; confirmed dedupe / bar-close / live-only kept.

**In progress**

- Windows VERIFY for Phases 5–8 (compile indicators, MSI with real binaries, demo recording).

**Blockers**

- Platform installs and Playback/replay still need the Windows PC.

**Next**

- Windows verify checklists in each indicator README + installer README.
- Record demo per DEMO-CHECKLIST.

---

## 2026-12-05 (Phase 8)

**Completed today**

- WiX per-user MSI authoring: `LiveWire.Installer` (Package + PlatformsDlg UI), payload staging, `scripts/build-installer.ps1`.
- Features: NT zip (Import-only), Quantower scripts folder, Sierra `Data` DLL; INSTALL.txt + FinishedDlg manual steps.

**In progress**

- Windows: `.\scripts\build-installer.ps1` with real binaries; install / bad-path / uninstall verify.

**Blockers**

- Cannot restore/build WiX or run msiexec from this Mac.
- Payload may contain stub DLLs until Sierra/Quantower builds are passed in.

---


## 2026-12-05 (Phase 7)

**Completed today**

- Sierra Chart ACSIL study: `LiveWireEmaCross.cpp`, `build.ps1`, README.
- VERIFY table from public ACSIL docs (manual loop, EMA, full recalc / download guards, HTTP POST, UTC).

**In progress**

- Windows: compile against real `sierrachart.h`, install DLL, 1m + tick replay verify.

**Blockers**

- Need real Sierra Chart / ACS_Source path if not `C:\SierraChart`.
- Cannot run MSVC ACSIL build from this Mac.

---


## 2026-12-05 (Phase 6)

**Completed today**

- Quantower indicator source: `LiveWireEmaCross.cs`, `.csproj.template`, README (no remote config).
- VERIFY table from public Quantower help/API (OnUpdate reasons, EMA, SetMarker, Period).

**In progress**

- Windows: merge generated Quantower Indicator `.csproj`, build, chart/replay verify.

**Blockers**

- Need generated `.csproj` (or filled REPLACE_* paths) and real Quantower install root if not `C:\Quantower`.
- Cannot build against `TradingPlatform.BusinessLayer.dll` from this Mac.

---


## 2026-12-05 (Phase 5)

**Completed today**

- NinjaTrader indicator source: `LiveWireEmaCross.cs`, Core copy scripts, README with compile/Playback/export steps.
- VERIFY table filled from public NT help guides (Draw, State, TimeZoneInfo, Dispatcher, Freeze).

**In progress**

- Windows compile + Playback verification (manual).

**Blockers**

- Need your real NinjaTrader install / Custom Indicators path if not `Documents\NinjaTrader 8`.
- Cannot compile or run Playback from this Mac.

---


## 2026-12-05 (Phases 3–4)

Discord sender; live dashboard + admin UI.

---

## 2026-12-04 (Phases 0–2)

Scaffold, Core, ingest.
