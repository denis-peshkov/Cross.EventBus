# Breaking changes (NuGet consumers)


Breaking changes for **Cross.EventBus**, grouped by **from → to** package version.
Sections are **newest first** (top) → **oldest last** (bottom). When skipping releases, apply every intervening section **from oldest to newest** (bottom-up through the relevant range).

| Upgrade path | Section |
|---|---|
| Pre-1.0 / unreleased → `1.0.0` | [From 0.0.0 to 1.0.0](#from-000-to-100) |

Breaking-change details live **only** in this file. [`Cross.EventBus/config.nuspec`](../Cross.EventBus/config.nuspec) `releaseNotes` should link here and must not duplicate the versioned sections.

---

## From 0.0.0 to 1.0.0

Release: [v1.0.0](https://github.com/denis-peshkov/Cross.EventBus/releases/tag/v1.0.0).

- **Batch consume does not run `IIntegrationEventHandlerBehavior`** (including `HeadersContextEventHandlerBehavior`). Single-message consume still restores `IHeadersContextAccessor` from metadata via that behavior. For batch, use `integrationEvent.Metadata`.
- **Event key stays `Type.Name`** (no namespace) for subscriptions and broker routing. Subscribing a second integration-event CLR type with the same short name throws `ArgumentException` instead of silently sharing one registry entry.
