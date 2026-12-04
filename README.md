# LiveWire EMA Crossover

Proof-of-concept trading ecosystem: three chart platforms detect a 20/50 EMA crossover, POST JSON to one ASP.NET Core API, which stores the signal, updates a public dashboard, and posts a Discord embed.

## Status

**Phases 5–8 indicator/installer source ready (UNVERIFIED on Windows).** Full setup guide lands in Phase 9.

| Phase | Scope | Machine |
|-------|--------|---------|
| 0–4 | Core library, API, Discord, dashboard, admin | macOS + `dotnet` CLI |
| 5–8 | NinjaTrader, Quantower, Sierra Chart, WiX MSI | Windows PC |
| 9 | README polish, `dist/`, demo checklist | Both |

## Prerequisites (Mac, Phases 0–4)

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (LTS)
- If installed via `dotnet-install.sh`, ensure PATH includes `~/.dotnet`:
  ```bash
  export DOTNET_ROOT="$HOME/.dotnet"
  export PATH="$HOME/.dotnet:$PATH"
  ```

## Quick verify (Phase 4)

```bash
HASH=$(./scripts/hash-admin-password.sh 'your-admin-password')
dotnet user-secrets set "LiveWire:ApiKey" "dev-test-key" --project server/LiveWire.Web
dotnet user-secrets set "Admin:Username" "admin" --project server/LiveWire.Web
dotnet user-secrets set "Admin:PasswordHash" "$HASH" --project server/LiveWire.Web
dotnet run --project server/LiveWire.Web
```

1. Open http://localhost:5241/ — leave it open.
2. `export LIVEWIRE_API_KEY=dev-test-key && ./scripts/send-test-signal.sh` — signal appears **without refresh**.
3. Open http://localhost:5241/admin — sign in, change Website title/colours, Save — open dashboard updates live.
4. `dotnet test LiveWire.sln`

See [docs/API.md](docs/API.md).

## Docs

- [docs/SPEC.md](docs/SPEC.md) — full build specification
- [docs/API.md](docs/API.md) — signal contract and endpoints
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — decisions (speak-from notes)
- [docs/DEMO-CHECKLIST.md](docs/DEMO-CHECKLIST.md) — recording checklist
- [docs/PROGRESS.md](docs/PROGRESS.md) — daily log

## Secrets

Never commit API keys, admin password hashes, Discord webhook URLs, or the SQLite database. Use user-secrets / environment variables (documented when the backend lands).
