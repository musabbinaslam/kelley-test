# LiveWire — Developer Handoff (2026-12-08)

Use this if you are picking up the evaluation on the **Windows laptop** (or syncing from GitHub). Read this before changing anything.

**GitHub:** https://github.com/musabbinaslam/kelley-test  
**Deadline context:** Tue Dec 8, 2026 (confirm with ticket).  
**Longer status:** [`docs/STATUS-2026-12-07.md`](STATUS-2026-12-07.md) · daily log: [`docs/PROGRESS.md`](PROGRESS.md)

---

## 1. Snapshot — how far we are

| Area | Status |
|------|--------|
| Shared core + tests | Done; `dotnet test` **65/65** green on Windows |
| ASP.NET API + SQLite + SignalR dashboard + admin | Done & **verified** |
| Discord send + PATCH resync | Done & **verified** |
| NinjaTrader 8 indicator + remote colours | Done & **verified** on Playback (MNQ) |
| Quantower indicator | Source + **real `.csproj` written**; **build/chart verify NOT finished** ← **you are here** |
| Sierra Chart ACSIL | Source only; not built |
| WiX MSI | Authored; needs real QT/Sierra DLLs + NT zip |
| Screen recording (7 scenes) | Partial; need QT + Sierra + MSI |
| Heartbeat `POST /api/v1/status` | Deferred (documented in README) |

**Roughly ~70% of the brief.** Remaining risk: Quantower, Sierra, real MSI, demo video.

---

## 2. Machines & paths

### Windows laptop (primary verify machine)

| Item | Value |
|------|--------|
| User | `basit` |
| Repo (nested folder name) | `C:\Users\basit\Downloads\Kelly Trading Software\Kelly Trading Software` |
| .NET SDK | `10.0.404` |
| PowerShell | **5.1** (use `-ExecutionPolicy Bypass`; no `-SkipHttpErrorCheck`) |
| Quantower root | `C:\Quantower` |
| Quantower BusinessLayer DLL | `C:\Quantower\TradingPlatform\v1.147.14\bin\TradingPlatform.BusinessLayer.dll` |
| Quantower indicator output | `C:\Quantower\Settings\Scripts\Indicators\LiveWireEmaCross` |
| NinjaTrader Custom Indicators | **`C:\Users\basit\OneDrive\Documents\NinjaTrader 8\bin\Custom\Indicators\`** (NOT local Documents — OneDrive is what NT reads) |

### Dev secrets (local only — never commit)

```text
LiveWire:ApiKey     = dev-test-key
Admin:Username      = admin
Admin:PasswordHash  = (from scripts\hash-admin-password.ps1)
Admin password used = your-admin-password   # literal string used when hashing
```

```powershell
cd "C:\Users\basit\Downloads\Kelly Trading Software\Kelly Trading Software"
dotnet run --project server\LiveWire.Web
# → http://localhost:5241/
```

Discord webhook was configured in admin. If the URL appeared in logs, **regenerate** it in Discord and re-save in Admin → Save webhook.

---

## 3. What already works (do not re-debug unless broken)

### API / dashboard

- `dotnet test LiveWire.sln` → 65 passed.
- Dashboard live via SignalR; admin website colours/title update live.
- Dedupe: same key → HTTP 200 `duplicate`, one DB row.

### NinjaTrader (Phase 5 verified)

1. Core copy: `powershell -ExecutionPolicy Bypass -File .\scripts\copy-ninjatrader-core.ps1`
2. Copy into **OneDrive** Custom Indicators path (see table above):
   - `LiveWireEmaCross.cs`
   - `LiveWire.Core\*.cs`
3. NinjaScript Editor → F5 compile → add **LiveWireEmaCross** on chart.
4. Settings: API `http://127.0.0.1:5241`, key `dev-test-key`, Send + Remote config = true.
5. **Playback Connection** + Market Replay data (MNQ worked).
6. **Critical:** historical arrows ≠ HTTP. Must **Play through** a cross in Realtime for dashboard rows.
7. Admin → NinjaTrader colours → Save → chart updated (purple/yellow observed).
8. Replaying same bars → `Signal duplicate` (correct).

### Discord (verified)

- Fresh non-stale signal → embed posts.
- Playback MNQ bars often `stale=True` → stored on dashboard, **no** Discord.
- Resync of stale rows “queues” but does nothing useful.
- Fresh signal + Save Discord embed + Resync → `PATCH … 200` / `Discord resync OK for signal N`.
- Admin always says “Resync queued”; trust the **`dotnet run` log** + Discord title change.

### Pitfalls already hit

| Issue | Fix |
|-------|-----|
| PS scripts blocked | `powershell -ExecutionPolicy Bypass -File ...` |
| `send-test-signal.ps1` `-SkipHttpErrorCheck` | Fixed for PS 5.1 (use updated script from repo) |
| NT files in wrong Documents folder | Use **OneDrive** Documents path |
| Empty chart | Need Playback + downloaded Market Replay |
| No new dashboard rows on re-play | Dedupe — expected |
| Quantower path for VS Algo | `C:\Quantower` |

---

## 4. YOU ARE HERE — Quantower (finish Phase 6)

### Already done on the Windows PC

- Quantower installed (Binance connection).
- VS 2022 + Quantower Algo extension; Quantower path set to `C:\Quantower`.
- Real project file written:

```text
...\indicators\Quantower\LiveWireEmaCross\LiveWireEmaCross.csproj
```

Contents point at:

- TFM: `net8.0-windows`
- HintPath: `C:\Quantower\TradingPlatform\v1.147.14\bin\TradingPlatform.BusinessLayer.dll`
- OutputPath: `C:\Quantower\Settings\Scripts\Indicators\LiveWireEmaCross`
- ProjectReference: `..\..\..\shared\LiveWire.Core\LiveWire.Core.csproj`

Indicator source should already be in that folder:

```text
indicators\Quantower\LiveWireEmaCross\LiveWireEmaCross.cs
```

### Exact next steps for the next developer

1. **Pull latest** from GitHub (`main`) onto the Windows repo folder if needed.  
   Note: `LiveWireEmaCross.csproj` may exist only on the Windows disk (generated locally). If missing after pull, recreate with the script in §4.1 below.

2. Open in **Visual Studio 2022** (not VS Code ASP.NET template):

   ```text
   File → Open → Project/Solution
   → ...\indicators\Quantower\LiveWireEmaCross\LiveWireEmaCross.csproj
   ```

3. Confirm Solution Explorer has **`LiveWireEmaCross.cs`** (our LiveWire code, not an empty stub).

4. **Build → Build Solution** (F6).  
   - Expect DLL under `C:\Quantower\Settings\Scripts\Indicators\LiveWireEmaCross\`.  
   - Paste/fix any compile errors (API VERIFY gaps possible).

5. Start API: `dotnet run --project server\LiveWire.Web`

6. Quantower → open a **1m** chart (Binance symbol with history) → add **LiveWireEmaCross**:
   - API base URL: `http://127.0.0.1:5241`
   - API key: `dev-test-key`
   - Send signals: true

7. Verify:
   - History: markers/arrows on past crosses, **no** flood of posts on load.
   - Live / new bars: one POST per confirmed cross → dashboard shows `platform: Quantower`.
   - Reload chart: no duplicate flood.

8. Update `docs/PROGRESS.md` and mark Quantower VERIFY rows in `indicators/Quantower/README.md`.

### 4.1 Recreate `.csproj` if missing

```powershell
$Repo = "C:\Users\basit\Downloads\Kelly Trading Software\Kelly Trading Software"
$QtRoot = "C:\Quantower"
$ProjDir = Join-Path $Repo "indicators\Quantower\LiveWireEmaCross"
$dll = Get-ChildItem "$QtRoot\TradingPlatform" -Recurse -Filter "TradingPlatform.BusinessLayer.dll" |
  Select-Object -First 1 -ExpandProperty FullName
$outDir = Join-Path $QtRoot "Settings\Scripts\Indicators\LiveWireEmaCross"
New-Item -ItemType Directory -Force -Path $ProjDir, $outDir | Out-Null

@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0-windows</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <LangVersion>latest</LangVersion>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
    <Platforms>AnyCPU</Platforms>
    <AlgoType>Indicator</AlgoType>
    <AssemblyName>LiveWireEmaCross</AssemblyName>
    <RootNamespace>LiveWireEmaCross</RootNamespace>
    <OutputPath>$outDir</OutputPath>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="TradingPlatform.BusinessLayer">
      <HintPath>$dll</HintPath>
      <Private>False</Private>
    </Reference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\..\shared\LiveWire.Core\LiveWire.Core.csproj" />
  </ItemGroup>
</Project>
"@ | Set-Content (Join-Path $ProjDir "LiveWireEmaCross.csproj") -Encoding UTF8
```

If the template insists on `net10.0` / different TFM, prefer **whatever builds against your installed `TradingPlatform.BusinessLayer.dll`** — do not invent paths.

**Do not** create a new ASP.NET project in VS Code for this step.

---

## 5. After Quantower — remaining work (order)

1. **Sierra Chart** — install; VS C++ workload;  
   `cd indicators\SierraChart; .\build.ps1 -SierraDir "C:\SierraChart"` (adjust paths); 1m + tick replay verify.  
   See `indicators/SierraChart/README.md`.

2. **NinjaTrader export** — Tools → Export → NinjaScript Add-On → zip for installer.

3. **MSI** — `.\scripts\build-installer.ps1` with real `-SierraDll`, `-QuantowerDll`, `-NinjaZip`.  
   Verify install / partial / uninstall. See `installer/LiveWire.Installer/README.md`.

4. **`publish-dist`** — fill `dist/` for submission.

5. **Demo recording** — all 7 scenes in `docs/DEMO-CHECKLIST.md`.

6. **Daily Discord update** — paste from `docs/PROGRESS.md`.

7. **Verbal prep** — speak from `docs/ARCHITECTURE.md` (architecture, dedupe, remote config).

---

## 6. Demo checklist readiness

| # | Scene | Ready? |
|---|--------|--------|
| 1 | All three indicators | NT only; need QT + Sierra |
| 2 | Crossover on dashboard | Yes |
| 3 | Discord embed | Yes |
| 4 | Website from admin | Yes |
| 5 | NT appearance from admin | Yes |
| 6 | Discord embed edited | Yes |
| 7 | Installer | No |

---

## 7. Repo hygiene

- Never commit: API keys, admin hashes, Discord webhooks, `*.db`, `dist/`, local `LiveWireEmaCross.csproj` with machine-specific paths **unless** the team agrees (prefer `.csproj.template` + handoff script).
- Junk file `20` in repo root was left untracked — delete if still present.
- Commit message style: short, why-focused (see existing history).

### Suggested first commit from Windows after QT builds

- Add verified notes to `docs/PROGRESS.md`
- Optionally commit a **sanitized** `LiveWireEmaCross.csproj` or document HintPath version `v1.147.14` in README
- Push to `https://github.com/musabbinaslam/kelley-test`

---

## 8. Contacts / speak-from one-liners

- **Architecture:** indicators → Core payload → ASP.NET ingest → SQLite → SignalR + Discord worker; NT ConfigPoller for appearance.
- **Dedupe:** bar-close only; client last-sent; server unique `DedupeKey`.
- **Remote config:** admin versioned JSON; NT poller background; apply on chart thread / `OnBarUpdate` + refresh.

---

*Handoff written so the next developer can open VS, build Quantower, and continue without redoing NT/Discord/API work.*
