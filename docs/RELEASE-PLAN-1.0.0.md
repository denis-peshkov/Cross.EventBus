Ниже — **проблемы внутри библиотеки**, по уровню критичности. Аудит по дельте ветки относительно базовой ветки (обычно `master`).

> **Версия:** `1.0.0` · **ветка:** `dev` · **база:** `origin/master` · **дата:** `2026-12-15`
>
> **Релиз (если есть):** https://github.com/denis-peshkov/Cross.EventBus/releases/tag/v1.0.0
>
> **Легенда:** ⬜ open · ✅ done · 🟨 partial / принято · ❌ blocker
>
> **Предыдущий план:** —
>
> Дельта: `origin/master...HEAD` — **30** коммита · **235** файлов · **+18652 / −0**. Open: C0 H4 M6 L0.

**CodeRabbit:**
- `2026-12-15` · logs `.cursor/skills/coderabbit/.cache/cr-dev-vs-origin-master-{contract,eventbus,rabbitmq,azureservicebus,integrationeventlog,meta}-20261215-152806.jsonl` · dirs leaf=lib+deps+tests (без соседних leaf) · ~63 raw / ~41 clustered findings (0 Critical, 53 Major→H, 9 Minor→M, 1 Trivial→L; WebSocket drops на части dep/test прогонов) → Open: C0 H4 M6 L0.

**PR:** [#1](https://github.com/denis-peshkov/Cross.EventBus/pull/1) (`merge dev into master`).

---

## Критично (безопасность)

---

## Высокий (логика / licensing / auth model)

### H8. IntegrationEventLog recovery / discovery
⬜ Event-type discovery by `IntegrationEvent` suffix misses valid subclasses; `ResilientTransaction` replay after partial saves; `PublishingFailed` must be recoverable for retry.

### H9. Subscriptions manager Clear / event key
⬜ `Clear()` should clear `_eventTypes` if reuse is supported; `GetEventKey` by simple name can collide across namespaces.

### H10. Packaged nuspec dependency groups
⬜ Empty `config.nuspec` `<dependencies>` across Contract / EventBus / Rabbit / ASB / IEL — confirm pack path fills groups; fix if consumers miss `Cross.Headers` / Logging / EF refs.

### H11. IntegrationLog size / IsEnabled
⬜ Compute payload size only when log level enabled; harden serialization so failures do not break callers (`GetByteCount` / fallback).

---

## Средний (противоречия / баги контрактов)

### M3. Retry policy context keys
⬜ `EventBusRetryPolicies` logging should `TryGetValue` for event/handler keys so missing context cannot replace the handler exception.

### M4. GetHandlersForEvent empty / snapshot
⬜ Return empty sequence when missing; snapshot list so callers do not enumerate the live internal collection.

### M5. PascalCase formatter internal casing
⬜ After first uppercased char, append remainder unchanged (preserve mixed-case parts).

### M7. GenericTypeExtensions nested generics
⬜ Guard backtick before `Remove` so nested types without `` ` `` do not throw.

### M8. AddCrossEventBus IConfiguration lookup
⬜ Prefer the last matching `IConfiguration` registration (override-friendly).

### M9. ASB health-check control test
⬜ Positive control: `UseAzureServiceBus` with health enabled registers `HealthCheckService`.

---

## Низкий (техдолг / несогласованности)

---

## Принято (осознанный trade-off)

- Первый публикуемый SemVer `1.0.0` с «пустого» `master` (нет stable `v*` tags → baseline `0.0.0` для BREAKING/changelog).
- Multi-package линия: `Contract` / facade / RabbitMQ / Azure Service Bus / IntegrationEventLog; sibling publish через async CI + local feed bootstrap; коридоры sibling `[0.0.0,1.0.0)` до первого publish.
- Shared Cursor rules/skills (вкл. frontend) в .NET-репо — multi-repo consistency.
- Product DX backlog (sagas / jobs / topic formatter / multi-handler queue / …) живёт в [`TO-DO.md`](TO-DO.md), не в open C/H/M/L этого плана; batch consumers закрыты в этой дельте.
- Formatter строит **consumer** endpoint (queue / subscription), не topic/exchange; `SubscriptionClientName` входит в имя consumer endpoint.
- Kebab/Pascal: стиль кусков + configurable separator + optional prefix/suffix; явный `AddHandler(..., endpointName)` важнее formatter.
- Azure Service Bus default subscription выровнен с Rabbit через `DefaultEndpointNameFormatter`.
- Версия пакета только из CI (`-p:Version=`), без `<Version>` / `PackageId` / NuGet Description·Tags·Readme в csproj.
- CA2007 = error в `.editorconfig`; в production — `.ConfigureAwait(false)` (кроме `Task.Yield`); тесты — CA2007 none.
- `wrap_extends_list_style = chop_if_long` — base/interface list не рубить по умолчанию.
- Batch bucket key = handler|event|group only; один `BatchOptions` на handler+event (первый `GetOrAdd` wins) — без ml/tl/cl в ключе.
- ASB topic/Subject = полное `type.Name` (как Rabbit), не короткое имя без `IntegrationEvent` — breaking для ранних ASB topology с короткими topic до первого public tag.
- Topology на **consumer** (первый `Subscribe*`): ASB topic+subscription+subject rule; Rabbit exchange+queue+bind. Отдельного provision job в библиотеке нет.
- ASB `PublishAsync` **не** создаёт topic (в отличие от Rabbit `ExchangeDeclare` на publish): у publisher часто только Send, не manage; topic без subscription всё равно дропает сообщение; topology уже поднимает Subscribe / внешний IaC. Опциональный ensure-on-publish / admin «некуда» — не паритет с Rabbit `BasicReturn`, только явный opt-in позже.
- Rabbit (`mandatory` + `BasicReturn` + confirms → throw): страховка unroutable; у ASB эквивалента на `Send` нет — silent drop на стороне брокера без сигнала publisher’у.
- #H5 Publish enrich: HTTP `RequestServices` или ambient `IScopeServiceProviderAccessor` (consume уже ставит `ScopeServiceProviderAccessorContext`); без этого — throw, не пустой `CreateScope`. Worker/job без HTTP обязан обернуть publish в тот же ambient context.
- Single consume: `IIntegrationEventHandlerBehavior` / `HeadersContextEventHandlerBehavior` → metadata в `IHeadersContextAccessor` (зеркало publish enrich). Batch: behaviors не вызываются, только `event.Metadata`.

---

## Закрыто (проверено в коде)

| # | Суть |
|---|---|
| ✅ #H5 EventBusService enrich scope | Publish enrichers from HTTP `RequestServices` or ambient `IScopeServiceProviderAccessor` (consume/worker); never empty `CreateScope` — throw if neither |
| ✅ #H5.1 Batch flush no ambient | Dismissed ambient on batch flush: batch is bulk ingest, not publish enrich; outbound publish (if any) must wrap like a job |
| ✅ #H5.2 Headers restore single only | Single: `HeadersContextEventHandlerBehavior` via `ProcessEventHandlerBehaviours`; batch: no behaviors / use `event.Metadata` |
| ✅ #H7.4 ASB subscribe sync | `SemaphoreSlim` around subscribe/unsubscribe/dispose; endpoint override first-wins; StartProcessing only on first handler (align Rabbit H7.4) |
| ✅ #H7.4 Rabbit consume start / endpoint races | `SemaphoreSlim` (as ASB) around subscribe topology; BasicConsume only on first handler; endpoint first-wins; close channel on event removed |
| ✅ #H7.3 Rabbit health check credentials | Health check amqp URI uses same host/user/password as `ConnectionFactory` (escaped); not host-only guest probe |
| ✅ #H7.2 Rabbit PublishAsync unroutable | ConfirmSelect + BasicReturn on publish channel; WaitForConfirmsOrDie; throw when mandatory return |
| ✅ #H7.1 Rabbit remove throw-fake-exception | Dropped production payload sentinel; nack path covered via throwing handler test |
| ✅ #M10 ASB broker test seam | `IAzureServiceBusBroker` + processor façade; Publish/Subscribe unit tests assert Send/topology/StartProcessing (full type.Name) |
| ✅ #M6 KebabCase duplicate separators | Do not append `-` on uppercase when the last emitted char is already a separator |
| ✅ #L1 IntegrationEvent XML remarks | Public `IntegrationEvent` remarks translated to English (`summary` + past-tense / cross-service side effects) |
| ✅ #H6.7 ASB event naming = Rabbit | Topic/Subject/subscription key = `type.Name` / `GetEventKey`; removed `IntegrationEvent` strip/append; dropped `AzureServiceBusConst` |
| ✅ #H6.6 ASB sender cache concurrency | `ConcurrentDictionary` + `AddOrUpdate` for `ServiceBusSender` (recreate when closed) |
| ✅ #H6.5 ASB dispose drain before Clear | `StopProcessingAsync` + `CloseAsync` on processors, then `_subsManager.Clear()` |
| ✅ #H6.4 ASB SubscribeDynamic starts processor | Dynamic subscribe: topic + subject rule + in-memory handler, then `StartProcessingAsync` on first handler for event name; unsubscribe deletes rule when none remain |
| ✅ #H6.3 ASB DeleteRule after last handler | `DeleteRuleAsync` / clear endpoint name only when no typed/batch/dynamic handlers remain for the event |
| ✅ #H6.2 ASB subscribe order | Topic + subject rule + in-memory handler before `StartProcessingAsync` (typed, batch, dynamic) |
| ✅ #H6.1 ASB message settle | Complete only when `ProcessEventAsync` returns true; `AbandonMessageAsync` on failure so broker redelivers immediately |
| ✅ #H4 HeadersContext Parse on bad metadata | dismissed: Parse throw on malformed UserId/SystemId is intentional; silent default worse; behavior try/catch logs and continues |
| ✅ #H3 Batch bucket / GroupBy lifecycle | Idle buckets reclaimed after flush; cancellation registrations disposed on complete; key stays handler\|event\|group (options not in key — see Принято) |
| ✅ #H2 EventBatchDispatcher shutdown | Dispose awaits in-flight flushes (message-limit + timer), not only leftover `_pending`; `_concurrency` disposed after drain; new enqueue rejected |
| ✅ #H1 Batch ack before flush | Rabbit ack only after successful process (batch awaits flush); nack+requeue on failure; ASB complete only when `ProcessEventAsync` returns true; Polly failures rethrown |
| ✅ #M2 Endpoint name formatters | `IEndpointNameFormatter`, Default / Kebab / Pascal, `SetEndpointNameFormatter`, separator/prefix/suffix |
| ✅ #M1 Per-handler endpoint name | `AddHandler(..., endpointName)`; Rabbit/ASB override; README + tests |
| ✅ Facade `AddCrossEventBus` + `AddHandler` | composition API, hosted subscribe, publish через `IEventBus` / enrichers |
| ✅ Transports | RabbitMQ + Azure Service Bus providers; Contract `IEventBusTransport` |
| ✅ Outbox | `IntegrationEventLog` + EF integration path |
| ✅ TFM | `net7.0`–`net11.0` на библиотеках и тестах |
| ✅ Unit tests | Contract / facade / providers / IntegrationEventLog edge + happy paths |
| ✅ Packaging | per-project `config.nuspec`; `update-nuspec-action@v3`; multi-sync / multi-async workflows |
| ✅ Breaking gate | `breaking-gate.yml` + `docs/BREAKING.md` scaffold |
| ✅ Repo / CI | branch-policy, backmerge, triage, issue/PR templates, CodeRabbit, GitVersion |
| ✅ Docs | README (вкл. batch + ConcurrencyLimit), CONTRIBUTING, CHANGELOG, BREAKING, ENDPOINT-NAME-FORMATTER; icon |
| ✅ Branding | `icon.png` / brand assets |
| ✅ ConfigureAwait / CA2007 | production awaits + `await using …ConfigureAwait(false)`; `InvokeHandlersAsync`; NoWarn без CA2007 |
| ✅ Csproj cleanup | убраны PackageId / Description / PackageReadme / Tags / hard-coded Version; Serilog из ASB; preview features = false |
| ✅ EditorConfig extends wrap | `chop_always` → `chop_if_long` для base/interface list |
| ✅ Batch consumers | `IIntegrationEventBatchHandler<T>`, `AddBatchHandler` / `SubscribeBatchAsync`, `EventBatchDispatcher` (MessageLimit / TimeLimit / ConcurrencyLimit / GroupBy); Rabbit + ASB; README + unit tests (full / timeout / group-by) |

---

## Что в библиотеке уже нормально

- Приложение публикует/подписывается только через facade `Cross.EventBus` (`IEventBus`), не через provider types.
- Default endpoint naming: `{EventName}.{SubscriptionClientName}`; optional per-handler override and `SetEndpointNameFormatter`.
- Batch: один endpoint, in-process accumulate; одиночные `AddHandler` не ломаются.
- Consumer breaking — только `docs/BREAKING.md` (пока нет published from→to; первый релиз).
- Library async path соблюдает CA2007; topic/exchange naming — backlog (`TO-DO`).

---

## Приоритет фиксов

1. **H8–H11**, затем **M3–M9**.
2. Product backlog вне дельты → [`TO-DO.md`](TO-DO.md).
