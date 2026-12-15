# Changelog — Cross.EventBus

Published versions: [GitHub Releases](https://github.com/denis-peshkov/Cross.EventBus/releases).

---

## v1.0.0 — 15 Dec 2026

### Added

- Initial NuGet line: `Cross.EventBus`, `Cross.EventBus.Contract`, RabbitMQ / Azure Service Bus providers, `Cross.EventBus.IntegrationEventLog` (`net7.0`–`net11.0`).
- Fluent host API: `AddCrossEventBus` + `AddHandler`, enrichers, hosted subscription startup.
- Per-handler endpoint name: `AddHandler<TEvent, THandler>("...")` overrides the default RabbitMQ queue / Azure Service Bus subscription name; omit the argument to keep existing naming.
- Endpoint name formatter: `SetEndpointNameFormatter` with `DefaultEndpointNameFormatter`, `KebabCaseEndpointNameFormatter`, and `PascalCaseEndpointNameFormatter` (event + `SubscriptionClientName`, configurable separator / prefix / suffix).
- Outbox path via IntegrationEventLog / EF integration.
- Unit tests across Contract, facade, providers, and IntegrationEventLog.
- Production awaits use `.ConfigureAwait(false)` (CA2007 enforced); handler dispatch extracted to `InvokeHandlersAsync`.
- Batch consumers: `IIntegrationEventBatchHandler<T>`, `AddBatchHandler` / `SubscribeBatchAsync`, message/time/concurrency limits and optional group-by (`EventBatchDispatcher`).

### Changed

- Package projects: no hard-coded `<Version>` / `PackageId` / NuGet Description·Tags·Readme; version comes from CI `-p:Version=`.
- Sibling packages: `ProjectReference` in the solution; SemVer corridors for siblings injected into `config.nuspec` on GitHub pack only.
- Azure Service Bus provider: drop unused direct `Serilog.AspNetCore` reference.
- `.editorconfig`: `wrap_extends_list_style = chop_if_long` (do not always split base/interface lists).

### Documentation

- README, `docs/CONTRIBUTING.md`, `docs/CHANGELOG.md`, `docs/BREAKING.md`, [`docs/ENDPOINT-NAME-FORMATTER.md`](ENDPOINT-NAME-FORMATTER.md); package icon in README.
- README: batch consumers (`AddBatchHandler`, MessageLimit / TimeLimit / ConcurrencyLimit / GroupBy).
- Product backlog: topic/exchange name formatter and remaining DX items in `docs/TO-DO.md`.

### CI / packaging

- GitVersion; multi-sync / multi-async pack workflows; `update-nuspec-action@v3`; breaking-gate, branch-policy, backmerge, triage.
- Issue / PR templates, CodeRabbit, Cursor rules & release-plan skills.
- Sibling package corridors `[0.0.0,1.0.0)` until first publish.

---

## Unreleased
