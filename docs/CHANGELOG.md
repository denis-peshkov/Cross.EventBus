# Changelog — Cross.EventBus

Published versions: [GitHub Releases](https://github.com/denis-peshkov/Cross.EventBus/releases).

---

## v1.0.0 — 15 Dec 2026

### Added

- Initial NuGet line: `Cross.EventBus`, `Cross.EventBus.Contract`, RabbitMQ / Azure Service Bus providers, `Cross.EventBus.IntegrationEventLog` (`net7.0`–`net11.0`).
- Fluent host API: `AddCrossEventBus` + `AddHandler`, enrichers, hosted subscription startup.
- Per-handler endpoint name: `AddHandler<TEvent, THandler>("...")` overrides the default RabbitMQ queue / Azure Service Bus subscription name; omit the argument to keep existing naming.
- Outbox path via IntegrationEventLog / EF integration.
- Unit tests across Contract, facade, providers, and IntegrationEventLog.

### Documentation

- README, `docs/CONTRIBUTING.md`, `docs/CHANGELOG.md`, `docs/BREAKING.md`; package icon in README.

### CI / packaging

- GitVersion; multi-sync / multi-async pack workflows; `update-nuspec-action@v3`; breaking-gate, branch-policy, backmerge, triage.
- Issue / PR templates, CodeRabbit, Cursor rules & release-plan skills.

---

## Unreleased

### Added

- Endpoint name formatter: `SetEndpointNameFormatter` with `DefaultEndpointNameFormatter`, `KebabCaseEndpointNameFormatter`, and `PascalCaseEndpointNameFormatter` (event + `SubscriptionClientName`, configurable separator / prefix / suffix); explicit `AddHandler(..., endpointName)` wins over the formatter.

### Changed

- Azure Service Bus default subscription name now follows `DefaultEndpointNameFormatter` (`{EventName}.{SubscriptionClientName}`) instead of only `SubscriptionClientName`.
