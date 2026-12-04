# Sierra Chart — LiveWire EMA Cross

**Status: UNVERIFIED on Windows.** Source was written against public ACSIL docs. Compile against **your** `ACS_Source\sierrachart.h` and test on 1m + tick replay before trusting behaviour.

Native ACSIL study — cannot reference `LiveWire.Core` (C#). Crossover rules and JSON escaping are duplicated in C++ to match the shared contract.

## Layout

```
indicators/SierraChart/
  LiveWireEmaCross.cpp   ← study (scsf_LiveWireEmaCross)
  build.ps1              ← MSVC Release x64 → Data\
  README.md
```

## Build (Windows)

```powershell
cd indicators\SierraChart
.\build.ps1
# or:
.\build.ps1 -SierraDir "D:\SierraChart" -AcsSource "D:\SierraChart\ACS_Source"
```

Defaults: `SierraDir=C:\SierraChart`, `AcsSource=<SierraDir>\ACS_Source`, output copied to `<SierraDir>\Data\LiveWireEmaCross_64.dll`.

Requires VS 2022 with **Desktop development with C++**.

## Chart verify

1. Start LiveWire.Web with a matching API key.
2. Analysis → Studies → **Add Custom Study** → **LiveWire EMA Cross**.
3. Inputs: API base URL, API key, Send signals = Yes.
4. Test on a **1 minute** chart and a **tick / number-of-trades** chart in **Replay**.

Expect:

| Check | Result |
|-------|--------|
| Full recalculation / reload | Arrows on history; **no** HTTP |
| Replay / live (bar just closed) | One POST per confirmed cross |
| Forming bar | Never evaluated for crosses |
| Stop API server | Chart keeps plotting; log lines on HTTP failure |

## VERIFY checklist (confirm on your Windows box)

| Item | Expected | Confirm |
|------|----------|---------|
| `#include "sierrachart.h"` + `SCDLLName` / `SCSFExport` | Matches ACS_Source examples | |
| `sc.ExponentialMovAvg(..., Index, Length)` manual loop | Signature in header | |
| Forming bar = `ArraySize - 1` never crossed | Spec closed-bar rule | |
| Send only when `!IsFullRecalculation`, `!ChartIsDownloadingHistoricalData`, `i == ArraySize - 2` | Spec live-only | |
| `ConvertDateTimeFromChartTimeZone(..., TIMEZONE_UTC)` + getters → ISO `Z` | UTC wire time | |
| `MakeHTTPPOSTRequest` + `Content-Type` / `X-Api-Key` | JSON body intact on server | |
| If headers/body mangled | Fall back to WinHTTP worker (not shipped until needed) | |
| DLL name `LiveWireEmaCross_64.dll` in `Data\` | Matches your SC version | |
| Install root | `C:\SierraChart` override? | **Tell agent** |

## HTTP note

ACSIL POST is asynchronous; completion re-enters the study with `sc.HTTPResponse`. The local API already accepts non-`application/json` Content-Types, but we still send JSON + API key headers. Confirm ingest logs once; if Sierra mangles the body, say so and we add the WinHTTP fallback.
