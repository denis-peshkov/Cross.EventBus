[![License](https://img.shields.io/badge/license-Apache%202.0-blue)](LICENSE.md)
[![GitHub Release Date](https://img.shields.io/github/release-date/denis-peshkov/Cross.EventBus?label=released)](https://github.com/denis-peshkov/Cross.EventBus/releases)
[![NuGetVersion](https://img.shields.io/nuget/v/Cross.EventBus.svg)](https://nuget.org/packages/Cross.EventBus/)
[![NugetDownloads](https://img.shields.io/nuget/dt/Cross.EventBus.svg)](https://nuget.org/packages/Cross.EventBus/)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=Cross.EventBus&metric=coverage)](https://sonarcloud.io/summary/new_code?id=Cross.EventBus)
[![issues](https://img.shields.io/github/issues/denis-peshkov/Cross.EventBus)](https://github.com/denis-peshkov/Cross.EventBus/issues)
[![.NET PR](https://github.com/denis-peshkov/Cross.EventBus/actions/workflows/dotnet.yml/badge.svg?event=pull_request)](https://github.com/denis-peshkov/Cross.EventBus/actions/workflows/dotnet.yml)

![Size](https://img.shields.io/github/repo-size/denis-peshkov/Cross.EventBus)
[![GitHub contributors](https://img.shields.io/github/contributors/denis-peshkov/Cross.EventBus)](https://github.com/denis-peshkov/Cross.EventBus/contributors)
[![GitHub commits since latest release (by date)](https://img.shields.io/github/commits-since/denis-peshkov/Cross.EventBus/latest?label=new+commits)](https://github.com/denis-peshkov/Cross.EventBus/commits/master)
![Activity](https://img.shields.io/github/commit-activity/w/denis-peshkov/Cross.EventBus)
![Activity](https://img.shields.io/github/commit-activity/m/denis-peshkov/Cross.EventBus)
![Activity](https://img.shields.io/github/commit-activity/y/denis-peshkov/Cross.EventBus)

![TFM](https://img.shields.io/badge/TFM-net7.0%20%7C%20net8.0%20%7C%20net9.0%20%7C%20net10.0%20%7C%20net11.0-512BD4)

# Cross.EventBus

<img src="icon.png" alt="EventBus" width="25%" />

.NET integration-event bus for distributed applications and SOA. Applications publish and subscribe only through the `Cross.EventBus` facade. RabbitMQ and Azure Service Bus are transports.

Main Features:

* **Application facade**

  `AddCrossEventBus` always registers `EventBusService` as `IEventBus`. Publish goes through enrichers, then `IEventBusTransport`. Providers do not register the application-facing `IEventBus`.

* **Fluent host setup**

  One composition block selects the transport, optional outbox, and handlers. Handlers are added to DI and subscribed when the host starts (`EventBusSubscriptionHostedService`).

* **Batch consumers**

  `AddBatchHandler` + `IIntegrationEventBatchHandler<T>` — flush by message count or time limit (optional group-by).

* **Transports**

  `UseRabbitMq` and `UseAzureServiceBus` register `IEventBusTransport` only. Health checks are on by default and can be named or disabled from the builder.

* **Outbox**

  `UseOutbox<TDbContext>` (`Cross.EventBus.IntegrationEventLog`) stores integration events in the database and publishes them after commit.

* **.NET frameworks**

  Libraries target **net7.0–net11.0**.

**Supported frameworks:** .NET 7, .NET 8, .NET 9, .NET 10, .NET 11

Brand assets: [brand.svg](brand.svg), [brand.png](brand.png), [brand.ico](brand.ico), [icon.ico](icon.ico), [img/](img/).

Backlog: [`docs/TO-DO.md`](docs/TO-DO.md).

## Packages

| Package | Role |
|---|---|
| `Cross.EventBus.Contract` | `IEventBusTransport`, integration events, handlers, subscriptions, enrichers |
| `Cross.EventBus` | `IEventBus`, `EventBusService`, builder, hosted subscribe |
| `Cross.EventBus.Providers.RabbitMQ` | RabbitMQ transport |
| `Cross.EventBus.Providers.AzureServiceBus` | Azure Service Bus transport |
| `Cross.EventBus.IntegrationEventLog` | Outbox |

Host set: **Contract** (pulled by the facade) + **Cross.EventBus** + one provider. Add **IntegrationEventLog** when using the outbox.

## Install NuGet package

Install [_Cross.EventBus_](https://www.nuget.org/packages/Cross.EventBus/) and one provider into your .NET project:

```powershell
Install-Package Cross.EventBus
Install-Package Cross.EventBus.Providers.RabbitMQ
```

or

```bash
dotnet add package Cross.EventBus
dotnet add package Cross.EventBus.Providers.RabbitMQ
```

Azure Service Bus instead of RabbitMQ:

```bash
dotnet add package Cross.EventBus.Providers.AzureServiceBus
```

Outbox:

```bash
dotnet add package Cross.EventBus.IntegrationEventLog
```

```xml
<PackageReference Include="Cross.EventBus" Version="…" />
<PackageReference Include="Cross.EventBus.Providers.RabbitMQ" Version="…" />
<!-- or Cross.EventBus.Providers.AzureServiceBus -->
<!-- optional: Cross.EventBus.IntegrationEventLog -->
```

## Getting started

`IConfiguration` is taken from the host. Handlers are registered in DI and subscribed on host start.

```csharp
services.AddCrossEventBus(bus =>
{
    bus.UseRabbitMq();
    // or: bus.UseAzureServiceBus();
    // bus.UseRabbitMq(o => { o.Enabled = false; o.Name = "ordering"; o.HealthChecks = hc; });

    // bus.UseOutbox<MyDbContext>();

    // bus.SetEndpointNameFormatter(new PascalCaseEndpointNameFormatter(prefix: "ordering"));

    bus.AddHandler<OrderStartedIntegrationEvent, OrderStartedIntegrationEventHandler>("ordering.order-started"); // optional; wins over formatter
    bus.AddHandler<OrderPaidIntegrationEvent, OrderPaidIntegrationEventHandler>();

    // Batch: accumulate N messages or wait timeout, then Handle(IReadOnlyList<T>)
    // bus.AddBatchHandler<OrderLineAddedIntegrationEvent, OrderLineAddedBatchHandler>(
    //     o =>
    //     {
    //         o.MessageLimit = 50;
    //         o.TimeLimit = TimeSpan.FromSeconds(2);
    //         o.ConcurrencyLimit = 2; // max parallel batch flushes for the same handler/group (default 1)
    //     },
    //     endpointName: "ordering.order-lines");
});
```

Optional endpoint name sets the RabbitMQ queue / Azure Service Bus subscription name and wins over `SetEndpointNameFormatter`. Without either, the default is `{EventName}.{SubscriptionClientName}`.

### Batch consumers

Implement `IIntegrationEventBatchHandler<TEvent>` and register with `AddBatchHandler`. Options: `MessageLimit`, `TimeLimit`, `ConcurrencyLimit` (parallel flushes per handler/group, default `1`), optional `GroupBy` (typed overload). Events accumulate in-process per handler/group; the transport still uses one endpoint. Single-message `AddHandler` subscriptions are unchanged.

### Headers context and publishing outside HTTP

#### What `IHeadersContextAccessor` is for

`IHeadersContextAccessor` holds fields that belong to the **current HTTP request** (correlation id, system id, business id, language, currency, user id, access token, user-agent kind, …). In the HTTP pipeline those values are filled by middleware and treated as **already validated** — code that reads the accessor can assume they describe the active request.

When you publish an integration event you **break the HTTP chain**: the consumer process has no `HttpContext` and would not see those values. To keep the context across the bus:

1. On **publish**, `HeadersContextEventEnricher` copies `IHeadersContextAccessor` into the event **metadata**.
2. On **consume**, `HeadersContextEventHandlerBehavior` reads metadata and restores `IHeadersContextAccessor` for the handler.

Restore must happen inside a **separate DI scope per message**. Concurrent consumers must not share one accessor instance — otherwise they overwrite each other’s headers.

#### Where publish takes the accessor from

`IEventBus` (`EventBusService`) is a singleton. It must not resolve scoped enrichers / `IHeadersContextAccessor` from the root provider, and it must not call `CreateScope()` with an empty accessor (that would silently publish without real headers). Enrichment resolves the provider in this order:

1. **HTTP** — `HttpContext.RequestServices` (middleware already filled `IHeadersContextAccessor`).
2. **Ambient** — `IScopeServiceProviderAccessor` set via `ScopeServiceProviderAccessorContext` (consume already wraps each message this way; jobs/workers must do the same).
3. Otherwise — **throw**.

Ambient alone only points enrichers at a scope. It does **not** fill `IHeadersContextAccessor`. Someone must put correct values into that scope’s accessor before publish.

If `CorrelationId` is still `default`, `WithHeadersContextMetadata` writes **no** headers metadata (the event goes out without that context).

#### Jobs and background services

A job / hosted service has no HTTP request and nothing fills `IHeadersContextAccessor` for you. The job owns the unit of work: create a scope, fill the accessor for that work, wrap with ambient context, then publish.

```csharp
using Cross.DependencyInjection; // IScopeServiceProviderAccessor, ScopeServiceProviderAccessorContext
using Cross.EventBus.Integrations;
using Microsoft.Extensions.DependencyInjection;

public sealed class SomeBackgroundJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IEventBus _eventBus;

    public SomeBackgroundJob(IServiceScopeFactory scopeFactory, IEventBus eventBus)
    {
        _scopeFactory = scopeFactory;
        _eventBus = eventBus;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var headers = scope.ServiceProvider.GetRequiredService<IHeadersContextAccessor>();
        headers.CorrelationId = Guid.NewGuid(); // or copy from the job trigger
        headers.SystemId = 1;                   // system / config identity
        // headers.UserId = ...;                // only when this work has a real user

        using (new ScopeServiceProviderAccessorContext(scope.ServiceProvider))
        {
            var integrationEvent = new MyIntegrationEvent(/* ... */);
            await _eventBus.PublishAsync(integrationEvent);
        }
    }
}
```

Rules:

- Resolve `IHeadersContextAccessor` from the **scope**, not from the root provider.
- `IEventBus` may stay a singleton injection; enrichment uses the ambient scope at publish time.
- If the job was started from an HTTP request or a previous event, **copy** known header values into the job scope instead of inventing a blank system context.
- For cron / scheduled / pure system work: set a new `CorrelationId`, a system `SystemId`, and leave user fields empty (or set a service identity if your policy requires it).
- If a handler already runs under consume’s ambient scope and publishes again, headers are already restored — no extra wrap is needed for that republish.

Publish through `IEventBus` (`Cross.EventBus.Integrations`). Tests can call `AddCrossEventBus(configuration, configure)` when configuration is not already a singleton on the collection.

Configuration keys (`EventBusConst` in `Cross.EventBus.Contract`):

- `EventBusConnection`
- `SubscriptionClientName`
- RabbitMQ also uses `EventBusUserName`, `EventBusPassword`, `EventBusRetryCount`
- optional `EventBusProvider` when the host chooses the transport

Applications take `IEventBus` from `Cross.EventBus`. Providers register only `IEventBusTransport`. The facade is always registered by `AddCrossEventBus`.

`AddRabbitMqModule`, `AddAzureServiceBusModule`, `AddQueueModule`, and `AddQueue` still compile and are obsolete. `AddQueue` is a no-op.

Default queue / subscription name: `{EventName}.{SubscriptionClientName}` (`DefaultEndpointNameFormatter`). Override globally with `SetEndpointNameFormatter` (`KebabCaseEndpointNameFormatter`, `PascalCaseEndpointNameFormatter`, …). Details: [`docs/ENDPOINT-NAME-FORMATTER.md`](docs/ENDPOINT-NAME-FORMATTER.md).

## Build and test

```bash
dotnet build Cross.EventBus.slnx
```

```bash
dotnet test Cross.EventBus.slnx -f net8.0
```

## Issues and Pull Request

Contribution is welcomed. If you would like to provide a PR please add some testing.

- [Report an issue](https://github.com/denis-peshkov/Cross.EventBus/issues/new/choose)
- [Open pull requests](https://github.com/denis-peshkov/Cross.EventBus/pulls)
- [Contributing](docs/CONTRIBUTING.md)

## How To's

Please use the [Wiki](https://github.com/denis-peshkov/Cross.EventBus/wiki) for documentation and usage examples.

Getting started and package roles are in this README. Behaviour is covered by `Cross.EventBus.Tests`, provider tests, and `Cross.EventBus.IntegrationEventLog.Tests` (clone the repository; test projects are not in the NuGet packages).

## Roadmap

- ~~Fluent `AddCrossEventBus` + `AddHandler` (subscribe on host start)~~
- ~~Per-handler endpoint name~~
- ~~Endpoint name formatter~~
- ~~Batch consumers~~
- Job consumers
- Several handlers on one queue
- Opt out of automatic subscribe
- Sagas / state machines
- Amazon SQS (SNS+SQS) transport
- Apache Kafka transport
- In-Memory transport

Details: [`docs/TO-DO.md`](docs/TO-DO.md).

## Release notes

See [docs/CHANGELOG.md](docs/CHANGELOG.md). Breaking changes: [docs/BREAKING.md](docs/BREAKING.md).
