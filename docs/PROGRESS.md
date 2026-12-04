# Progress log

Daily entries for Discord updates. Newest first.

---

## 2026-12-04 (Phase 1)

**Completed today**

- Phase 1 shared core: `CrossoverDetector`, `SignalPayload`, `TimeframeFormat`, `FlatJson`, `IHttpPoster`/`HttpWebRequestPoster`, `SignalSender`, `ConfigPoller`, `NinjaTraderAppearanceConfig`.
- Unit tests green (44 in `LiveWire.Core.Tests`).
- `docs/ARCHITECTURE.md` Phase 1 section written.

**In progress**

- None (Phase 1 complete; waiting for verification / continue).

**Blockers**

- `System.Net.Http` vs `HttpWebRequest` VERIFY deferred until NinjaTrader is on the Windows PC (Phase 5).
- Platform install paths still deferred to Phase 5.

**Next**

- User verifies: `dotnet test LiveWire.sln`.
- On “continue”: Phase 2 — backend ingest (EF SQLite, `POST /api/v1/signals`, dedupe, staleness, `send-test-signal` scripts).

---

## 2026-12-04 (Phase 0)

**Completed today**

- Installed .NET SDK 10.0.404 on Mac (`dotnet-install.sh` to `~/.dotnet`; Homebrew cask needed sudo).
- Phase 0 scaffold: `LiveWire.sln`, four stub projects, `.gitignore`, docs (`SPEC`, `API`, `ARCHITECTURE`, `DEMO-CHECKLIST`), dual `scripts/*.ps1` + `*.sh`, indicator/installer placeholders.
- `dotnet build` and `dotnet test` green on macOS.

**In progress**

- None (Phase 0 complete).

**Blockers**

- Platform install paths deferred to Phase 5 (Windows PC).
- Visual Studio 2022 / trading platforms / WiX not on this Mac (by design).

**Next**

- Phase 1 — `LiveWire.Core` + unit tests.
