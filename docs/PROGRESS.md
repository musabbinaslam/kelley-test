# Progress log

Daily entries for Discord updates. Newest first.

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

**Next**

- You: stage real DLLs/zip → build MSI → verify three install cases.
- Then Phase 9 finish (README, schema.sql, DEMO-CHECKLIST, dist/).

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
