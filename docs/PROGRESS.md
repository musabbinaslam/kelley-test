# Progress log

Daily entries for Discord updates. Newest first.

---

## 2026-12-04

**Completed today**

- Installed .NET SDK 10.0.404 on Mac (`dotnet-install.sh` to `~/.dotnet`; Homebrew cask needed sudo).
- Phase 0 scaffold: `LiveWire.sln`, four stub projects, `.gitignore`, docs (`SPEC`, `API`, `ARCHITECTURE`, `DEMO-CHECKLIST`), dual `scripts/*.ps1` + `*.sh`, indicator/installer placeholders.
- `dotnet build` and `dotnet test` green on macOS.

**In progress**

- None (Phase 0 complete; waiting for verification / continue).

**Blockers**

- Platform install paths deferred to Phase 5 (Windows PC).
- Visual Studio 2022 / trading platforms / WiX not on this Mac (by design).

**Next**

- User verifies Phase 0 (`dotnet build` / `dotnet test`).
- On “continue”: Phase 1 — `LiveWire.Core` (CrossoverDetector, FlatJson, SignalSender, ConfigPoller) + unit tests.
