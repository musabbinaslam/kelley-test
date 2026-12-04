# NinjaTrader 8 — LiveWire EMA Cross

**Status: UNVERIFIED on Windows.** Source was written against public NinjaTrader help-guide pages and the Phase 5 spec. Compile and Playback-test on your PC before trusting behaviour.

## What to install

1. From the repo root (any OS):
   ```bash
   ./scripts/copy-ninjatrader-core.sh
   # Windows: .\scripts\copy-ninjatrader-core.ps1
   ```
2. Copy into NinjaTrader custom indicators (default path — **confirm on your machine**):
   ```
   %USERPROFILE%\Documents\NinjaTrader 8\bin\Custom\Indicators\
   ```
   Place:
   - `LiveWireEmaCross.cs`
   - entire `LiveWire.Core\` folder of `.cs` files (same namespace `LiveWire.Core`)

## Compile (manual — inside NinjaTrader)

1. Open NinjaTrader 8.
2. **New** → **NinjaScript Editor** (or Control Center → New → NinjaScript Editor).
3. Press **F5** (compile). Fix any errors that appear (report them back — VERIFY gaps).
4. Open a chart → Indicators → add **LiveWireEmaCross**.
5. Set **API base URL** (e.g. `http://127.0.0.1:5241`), **API key**, **Send signals** = true, **Remote config** = true.

## Demo verify (Playback)

1. Start LiveWire.Web with matching API key.
2. Control Center → Connections → **Playback Connection**.
3. Open a **1 minute** chart with Market Replay data for an instrument that has crosses.
4. Add LiveWireEmaCross; press Play.

Expect:

| Check | Result |
|-------|--------|
| Historical load | Arrows on past crosses; **no** HTTP posts |
| During Playback (Realtime) | One POST per confirmed cross |
| Reload chart | No duplicate flood |
| Admin → NinjaTrader colours | Chart updates within poll interval (~30s) even if flat |
| Stop API server | Chart keeps plotting; sender logs failures |

## Export / import add-on (distribution)

**Export**

1. Tools → Export → NinjaScript Add-On…
2. Select `LiveWireEmaCross` (and ensure Core sources are included if prompted).
3. Save the zip for the installer (Phase 8).

**Import**

1. Tools → Import → NinjaScript Add-On…
2. Choose the zip → compile if asked.

## VERIFY checklist (confirm on your Windows box)

| Item | Expected | Confirm |
|------|----------|---------|
| `Draw.ArrowUp(this, tag, false, 0, y, brush)` | Official signature | |
| `State.Realtime` during Playback | Docs say replay runs as realtime | |
| `TimeZoneInfo.ConvertTime(Time[0], Core.Globals.GeneralOptions.TimeZoneInfo, Utc)` | App TZ → UTC | |
| `ChartControl.Dispatcher.InvokeAsync` + `ForceRefresh()` | UI refresh after remote config | |
| Custom `SolidColorBrush` + `Freeze()` | Required for thread safety | |
| `System.Net.Http` in default NT refs | Spec: stay on `HttpWebRequest` unless present | |
| Install path | `Documents\NinjaTrader 8` override? | **Tell agent your real path** |

## Bar timestamp note

`Time[0]` is converted from the application time zone to UTC. For time-based bars NinjaTrader typically stamps the **bar open**; that is fine because the server dedupe key includes `platform`.
