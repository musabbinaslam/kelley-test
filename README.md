# LiveWire EMA Crossover

Three chart platforms detect a **20/50 EMA crossover** on bar close, POST JSON to one ASP.NET Core API, which stores the signal (deduped), updates a live dashboard, and posts/edits Discord embeds. NinjaTrader appearance can be changed from the admin panel without recompiling.

## Status

**Phases 0–9 source complete.** Phases 0–4 verified on macOS (`dotnet test` green). Phases 5–8 (NinjaTrader, Quantower, Sierra Chart, WiX) are authored against public platform docs and remain **UNVERIFIED** until compiled/run on the Windows PC.

## Repository layout

```
shared/LiveWire.Core/          Detection, FlatJson, SignalSender, ConfigPoller (netstandard2.0)
server/LiveWire.Web/           ASP.NET Core API + Razor dashboard/admin + Discord worker
indicators/NinjaTrader/        NinjaScript source + Core copy scripts
indicators/Quantower/          Quantower indicator (+ .csproj.template)
indicators/SierraChart/        ACSIL study + build.ps1
installer/LiveWire.Installer/  Per-user WiX MSI
docs/                          SPEC, API, ARCHITECTURE, schema.sql, DEMO-CHECKLIST
scripts/                       build / test helpers (.ps1 + .sh where used on Mac)
dist/                          Filled by publish-dist (git-ignored)
```

## Prerequisites

| Machine | Need |
|---------|------|
| Mac (Phases 0–4, 9 publish web) | [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) |
| Windows (Phases 5–8) | VS 2022 (desktop + C++), NinjaTrader 8, Quantower, Sierra Chart, WiX SDK via NuGet |

If `dotnet` was installed with `dotnet-install.sh`:

```bash
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
```

## Quick start (API + dashboard)

```bash
# 1) Admin password hash
HASH=$(./scripts/hash-admin-password.sh 'your-admin-password')

# 2) Secrets (never commit)
dotnet user-secrets set "LiveWire:ApiKey" "dev-test-key" --project server/LiveWire.Web
dotnet user-secrets set "Admin:Username" "admin" --project server/LiveWire.Web
dotnet user-secrets set "Admin:PasswordHash" "$HASH" --project server/LiveWire.Web

# 3) Run
dotnet run --project server/LiveWire.Web
# → http://localhost:5241/
```

Verify:

1. Leave `/` open.
2. `export LIVEWIRE_API_KEY=dev-test-key && ./scripts/send-test-signal.sh` — signal appears **without refresh**.
3. Second send → HTTP 200 `{"duplicate":true}`, still one row.
4. `/admin` → change Website title/colours → dashboard updates live.
5. `dotnet test LiveWire.sln`

See [docs/API.md](docs/API.md) for the signal contract and admin/Discord endpoints. Example config: [server/LiveWire.Web/appsettings.Example.json](server/LiveWire.Web/appsettings.Example.json).

## Indicators (Windows)

### NinjaTrader 8

1. `.\scripts\copy-ninjatrader-core.ps1`
2. Copy into `Documents\NinjaTrader 8\bin\Custom\Indicators\` (confirm your path).
3. NinjaScript Editor → **F5** → add **LiveWireEmaCross** (API URL + key).
4. Playback 1m: history arrows with no posts; live one POST per cross; admin colours within ~30s.

Details: [indicators/NinjaTrader/README.md](indicators/NinjaTrader/README.md).

### Quantower

1. Create project from Quantower Algo **Indicator** template; merge [`.csproj.template`](indicators/Quantower/LiveWireEmaCross/LiveWireEmaCross.csproj.template) / generated `.csproj` + `ProjectReference` to `LiveWire.Core`.
2. Build into `Settings\Scripts\Indicators\LiveWireEmaCross`.
3. Chart: markers on history, HTTP only on live `NewBar`.

Details: [indicators/Quantower/README.md](indicators/Quantower/README.md).

### Sierra Chart

```powershell
cd indicators\SierraChart
.\build.ps1   # -SierraDir / -AcsSource if not C:\SierraChart
```

Add Custom Study **LiveWire EMA Cross**. Verify 1m + tick replay; no HTTP on full recalculation.

Details: [indicators/SierraChart/README.md](indicators/SierraChart/README.md).

## Installer (Windows)

```powershell
.\scripts\build-installer.ps1 `
  -SierraDll ".\indicators\SierraChart\out\LiveWireEmaCross_64.dll" `
  -QuantowerDll "<qt>\LiveWireEmaCross.dll" `
  -NinjaZip "<exported>\LiveWireEmaCross.zip"
```

Produces `dist\LiveWireEmaCross.msi` (per-user; NT zip for Import only; never writes into NT assemblies).

Details: [installer/LiveWire.Installer/README.md](installer/LiveWire.Installer/README.md).

## Fill `dist/`

```bash
# Mac / Linux — web publish + docs
./scripts/publish-dist.sh

# Windows — web + optional MSI
.\scripts\publish-dist.ps1 -IncludeInstaller -SierraDll "..." -QuantowerDll "..." -NinjaZip "..."
```

## Docs

| Doc | Purpose |
|-----|---------|
| [docs/SPEC.md](docs/SPEC.md) | Full build specification |
| [docs/API.md](docs/API.md) | Wire contract and endpoints |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Speak-from decisions per phase |
| [docs/schema.sql](docs/schema.sql) | SQLite schema |
| [docs/DEMO-CHECKLIST.md](docs/DEMO-CHECKLIST.md) | Recording checklist |
| [docs/PROGRESS.md](docs/PROGRESS.md) | Daily log |

## Scope cuts (honest)

Cut order from the brief — what we deferred vs kept:

| Item | Status |
|------|--------|
| Installer custom dialog | **Shipped** (`PlatformsDlg`) |
| Admin website live preview | **Shipped** (cheap preview on admin page) |
| Optional `POST /api/v1/status` heartbeat | **Deferred** — indicators update status via accepted signals; no separate heartbeat endpoint |
| Dedupe / bar-close / live-only send | **Never cut** |

Platform paths and compiles for NT / Quantower / Sierra / WiX must be confirmed on the Windows PC (marked VERIFY in each indicator README).

## Secrets

Never commit API keys, admin password hashes, Discord webhooks, or `*.db`. Use user-secrets or environment variables (`LiveWire__ApiKey`, `Admin__Username`, `Admin__PasswordHash`).
