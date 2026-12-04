# LiveWire Windows Installer (WiX)

**Status: UNVERIFIED on Windows.** Authoring targets WiX Toolset **5.0.2** SDK (`WixToolset.Sdk`). Confirm restore/build on your PC; an earlier major is acceptable if 5.x blocks you.

Per-user MSI with three optional platform features. Paths are detected, shown on a custom dialog, and overridable on the command line.

## Build

```powershell
# From repo root (Windows)
.\scripts\build-installer.ps1

# Optional: pass real binaries
.\scripts\build-installer.ps1 `
  -SierraDll ".\indicators\SierraChart\out\LiveWireEmaCross_64.dll" `
  -QuantowerDll "C:\Quantower\Settings\Scripts\Indicators\LiveWireEmaCross\LiveWireEmaCross.dll" `
  -NinjaZip ".\path\to\exported\LiveWireEmaCross.zip"
```

Output: `dist\LiveWireEmaCross.msi`

WiX restores from NuGet (open-source; **no interactive licence click**). VERIFY the SDK version resolves on first build.

## What gets installed

| Feature | Destination | Notes |
|---------|-------------|--------|
| Common | `%LocalAppData%\LiveWire\EMACross\INSTALL.txt` | Always |
| NinjaTrader | same folder `\LiveWireEmaCross.zip` | Import from inside NT — **never** writes into NT assemblies |
| Quantower | `<QTDIR>\Settings\Scripts\Indicators\LiveWireEmaCross\` | VERIFY path on your install |
| Sierra Chart | `<SIERRADIR>\Data\LiveWireEmaCross_64.dll` | Files-in-use prompt if SC is running |

## Properties

| Property | Default detection |
|----------|-------------------|
| `NTDIR` | `%USERPROFILE%\Documents\NinjaTrader 8` |
| `SIERRADIR` | `C:\SierraChart` |
| `QTDIR` | `C:\Quantower` (VERIFY) |
| `INSTALLNT` / `INSTALLQT` / `INSTALLSC` | `1` when path detected / checked |

```text
msiexec /i dist\LiveWireEmaCross.msi NTDIR="D:\NT" SIERRADIR="D:\SierraChart" QTDIR="D:\Quantower" INSTALLNT=1 INSTALLSC=1 INSTALLQT=0
```

## Verify (Phase 8)

1. Install with all three platforms detected → files in the three locations + INSTALL.txt.
2. Install with one path deliberately wrong / unchecked → other features still install.
3. Uninstall → LiveWire files gone; platform settings / other indicators untouched.
4. If no platforms checked → dialog exits without error and without copying platform files.

## Payload placeholders

`payload\` may contain stub DLLs (`MZ` only) until you pass real builds into `build-installer.ps1`. Do not demo with stubs.
