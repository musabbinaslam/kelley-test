# Demo checklist

The final screen recording must show:

1. All three indicators running on their platforms.
2. A confirmed crossover appearing on the web dashboard.
3. A Discord embed being generated.
4. The website's appearance changing from the admin panel.
5. The NinjaTrader chart's appearance changing from the admin panel.
6. An existing Discord embed being updated through the backend.
7. The installer working.

### Spoken explanations (prepare from `docs/ARCHITECTURE.md`)

- Architecture of the ecosystem (indicators → API → dashboard / Discord / remote config)
- Duplicate-signal prevention (bar-close rules, client guard, server dedupe key)
- Remote-configuration implementation (NinjaTrader poller + UI-thread apply)
