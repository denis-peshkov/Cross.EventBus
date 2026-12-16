# IEndpointNameFormatter

Formats the **consumer endpoint** name (RabbitMQ **queue** / Azure Service Bus **subscription**). It does **not** name the topic / exchange.

## Topology

| Piece | Source |
|---|---|
| Topic / exchange | Event type (`eventName`) |
| Subscription / queue | Consumer identity — event + `SubscriptionClientName`, so the topic shows which client subscribed |

`SubscriptionClientName` comes from configuration (`EventBusConst.SUBSCRIPTION_CLIENT_NAME`).

## Contract

```csharp
namespace Cross.EventBus.Contract.Formatters;

public interface IEndpointNameFormatter
{
    string Format(string eventName, string? subscriptionClientName);
}
```

## Priority

1. Explicit `AddHandler<TEvent, THandler>("…")` / `SubscribeAsync(..., endpointName)` — full name, formatter skipped.
2. Otherwise `IEndpointNameFormatter.Format(eventName, SubscriptionClientName)`.
3. DI default: `DefaultEndpointNameFormatter`.

## Setup

```csharp
services.AddCrossEventBus(bus =>
{
    bus.UseRabbitMq();

    bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(prefix: "ordering"));
    // bus.SetEndpointNameFormatter(new PascalCaseEndpointNameFormatter());
    // bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(separator: "__"));

    bus.AddHandler<OrderStartedIntegrationEvent, OrderStartedHandler>("ordering.order-started"); // wins over formatter
    bus.AddHandler<OrderPaidIntegrationEvent, OrderPaidHandler>();
});
```

## Built-in formatters

| Type | Behavior |
|---|---|
| `DefaultEndpointNameFormatter` | `{eventName}.{subscriptionClientName}` (no case change); if client is missing → `eventName` only |
| `KebabCaseEndpointNameFormatter` | Kebab-case for **event** and **client**, joined with separator (default `.`). Optional prefix/suffix |
| `PascalCaseEndpointNameFormatter` | PascalCase for **event** and **client**, joined with separator (default `.`). Optional prefix/suffix |

Constructor: `(string? prefix = null, string? suffix = null, string separator = ".")`  
Separator examples: `.`, `-`, `_`, `__`, `--`.

### Examples

| Formatter | Inputs | Result |
|---|---|---|
| Default | `OrderStartedIntegrationEvent`, `OrderingApi` | `OrderStartedIntegrationEvent.OrderingApi` |
| Kebab | same | `order-started-integration-event.ordering-api` |
| Kebab + prefix `ordering` | same | `ordering.order-started-integration-event.ordering-api` |
| Kebab + `__` | same | `order-started-integration-event__ordering-api` |
| Pascal | same | `OrderStartedIntegrationEvent.OrderingApi` |
| Pascal | `order-started`, `ordering-api` | `OrderStarted.OrderingApi` |

```csharp
bus.SetEndpointNameFormatter(new PascalCaseEndpointNameFormatter());
bus.SetEndpointNameFormatter(new PascalCaseEndpointNameFormatter(prefix: "Ordering", suffix: "Dev"));
bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(separator: "__"));
```

Prefix/suffix are optional (bounded context / environment), not a replacement for `SubscriptionClientName`.
