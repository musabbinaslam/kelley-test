# Quantower — LiveWire EMA Cross

**Status: UNVERIFIED on Windows.** Source was written against public Quantower help + API pages. Build and chart-test on your PC before trusting behaviour.

Remote appearance / config poller is **not** required for Quantower (spec).

## Layout

```
indicators/Quantower/LiveWireEmaCross/
  LiveWireEmaCross.cs              ← indicator
  LiveWireEmaCross.csproj.template ← path/TFM placeholders only
```

## Project setup (Windows — required)

1. In Visual Studio 2022: create a project from the **Quantower Algo → Indicator** template (name `LiveWireEmaCross`).
2. Copy the **generated `.csproj`** into this folder as `LiveWireEmaCross.csproj` (replace the template, or rename/fill the template).
3. Ensure it contains a project reference to Core:
   ```xml
   <ItemGroup>
     <ProjectReference Include="..\..\..\shared\LiveWire.Core\LiveWire.Core.csproj" />
   </ItemGroup>
   ```
4. Keep the template’s `TradingPlatform.BusinessLayer` `HintPath` and `OutputPath` from **your** install (do not invent version folders).
5. Replace the template’s indicator stub `.cs` with this repo’s `LiveWireEmaCross.cs` (or point the project at it).
6. Build (Debug/Release). Prefer **`dotnet build`** if Visual Studio is older than 18.0 (VS 2022 cannot target `net10.0`; Quantower v1.147.14’s BusinessLayer needs .NET 10). Example:
   ```powershell
   dotnet build .\LiveWireEmaCross.csproj -c Release
   ```
   Quantower should pick up the DLL from `Settings\Scripts\Indicators\LiveWireEmaCross` if `OutputPath` matches your install.

Default install root to confirm: `C:\Quantower` (tell the agent if different).

## Chart verify

1. Start LiveWire.Web with a matching API key.
2. Open Quantower → 1m chart → add **LiveWireEmaCross**.
3. Set **API base URL**, **API key**, **Send signals** = true.

Expect:

| Check | Result |
|-------|--------|
| Historical load | Markers on past crosses; **no** HTTP posts |
| Live / replay (`NewBar`) | One POST per confirmed cross |
| Reload chart | No duplicate flood |
| Stop API server | Chart keeps plotting; sender logs failures |

## VERIFY checklist (confirm on your Windows box)

| Item | Expected | Confirm |
|------|----------|---------|
| `UpdateReason.HistoricalBar` vs `NewBar` offsets | Hist: closed@0; NewBar: closed@1 | |
| `NewTick` never evaluates crosses | Forming bar ignored for signals | |
| `LinesSeries[0].SetMarker(offset, IndicatorLineMarker…)` | Official marker API | |
| `Core.Indicators.BuiltIn.EMA` + `AddIndicator` | Built-in help page | |
| `Time(offset)` Kind → UTC | Docs often UTC; Unspecified→UTC | |
| `HistoryAggregationTime.Period` | Timeframe wire string | |
| `HistoryAggregationTick` tick count property | Falls back to `1t` until confirmed | |
| Generated `.csproj` TFM / HintPath / OutputPath | Match BusinessLayer (v1.147.14 → `net10.0-windows`) | **Paste/path to agent** |
| Install root | `C:\Quantower` override? | **Tell agent** |

## Bar timestamp note

`Time(closedOffset)` is normalised to UTC for the wire contract. Dedupe includes `platform`, so open-vs-close stamp differences vs NinjaTrader are acceptable.
