Ниже — **проблемы внутри библиотеки**, по уровню критичности. Аудит по дельте ветки относительно базовой ветки (обычно `master`).

> **Версия:** `1.0.0` (closed) · **ветка:** `dev` · **база:** `origin/master` · **дата:** `2026-12-16`
>
> **Релиз (если есть):** https://github.com/denis-peshkov/Cross.EventBus/releases/tag/v1.0.0
>
> **Легенда:** ⬜ open · ✅ done · 🟨 partial / принято · ❌ blocker
>
> **Предыдущий план:** —
>
> Дельта: `origin/master...HEAD` — **81** коммита · **258** файлов · **+22305 / −0**. Open C/H/M/L пустые.

**CodeRabbit:**
- `2026-12-15` · logs `.cursor/skills/coderabbit/.cache/cr-dev-vs-origin-master-{contract,eventbus,rabbitmq,azureservicebus,integrationeventlog,meta}-20261215-152806.jsonl` · dirs leaf=lib+deps+tests (без соседних leaf) · ~63 raw / ~41 clustered findings (0 Critical, 53 Major→H, 9 Minor→M, 1 Trivial→L; WebSocket drops на части dep/test прогонов) → Open C/H/M/L пустые.

**PR:** [#1](https://github.com/denis-peshkov/Cross.EventBus/pull/1) (`merge dev into master`).

---

## Критично (безопасность)

---

## Высокий (логика / licensing / auth model)

---

## Средний (противоречия / баги контрактов)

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
- **Event key = `Type.Name`** (без namespace) для registry / Rabbit exchange / ASB topic+Subject; два разных CLR-типа с одним short name при подписке → `ArgumentException` (не тихий merge). Переход на `FullName` — отдельно: [`TO-DO.md`](TO-DO.md) `#M12` (не topic formatter).
- Committed `config.nuspec` `<dependencies>` остаются пустыми; pack в CI заполняет groups через `update-nuspec-action` + `inject-sibling-nuspec-deps.sh` (не дублировать sibling deps в git).
- `PascalCaseEndpointNameFormatter`: куски с разделителями → первая буква upper, хвост `ToLowerInvariant` (нормальный PascalCase: `order-IDs` → `OrderIds`). Сохранять mixed-case/акронимы внутри куска — не цель.
- Topology на **consumer** (первый `Subscribe*`): ASB topic+subscription+subject rule; Rabbit exchange+queue+bind. Отдельного provision job в библиотеке нет.
- ASB `PublishAsync` **не** создаёт topic (в отличие от Rabbit `ExchangeDeclare` на publish): у publisher часто только Send, не manage; topic без subscription всё равно дропает сообщение; topology уже поднимает Subscribe / внешний IaC. Опциональный ensure-on-publish / admin «некуда» — не паритет с Rabbit `BasicReturn`, только явный opt-in позже.
- Rabbit (`mandatory` + `BasicReturn` + confirms → throw): страховка unroutable; у ASB эквивалента на `Send` нет — silent drop на стороне брокера без сигнала publisher’у.
- **`IHeadersContextAccessor`** = контекст **одного** HTTP-запроса (middleware, считаем валидным). Не данные события и не «контекст батча».
- **Publish** разрывает HTTP-цепочку: `HeadersContextEventEnricher` пишет accessor → `event.Metadata` (`WithHeadersContextMetadata`). Если `CorrelationId == default` — headers metadata не пишутся.
- **Publish enrich scope (#H5):** singleton `IEventBus` берёт provider так — (1) HTTP `RequestServices`, (2) ambient `IScopeServiceProviderAccessor` / `ScopeServiceProviderAccessorContext`, (3) иначе **throw**. Запрещён пустой `CreateScope()` внутри bus (тихо терял бы headers).
- **Job / BG без HTTP:** приложение само создаёт scope, **заполняет** `IHeadersContextAccessor`, оборачивает `ScopeServiceProviderAccessorContext`, затем `PublishAsync`. Ambient только указывает scope; содержимое accessor — ответственность job (унаследовать от триггера или явный system/correlation).
- **Single-message consume:** `ProcessEventHandlerBehaviours` → `IIntegrationEventHandlerBehavior` (из коробки `HeadersContextEventHandlerBehavior`) восстанавливает metadata → accessor в **per-message** DI scope (+ ambient на этом scope для republish). Логика restore живёт в behavior, не в extension. ASB — тот же вызов behaviors, что Rabbit.
- **Batch ≠ headers:** batch = частота/размер flush (bulk). Один flush-scope **не** представляет N входящих контекстов; auto-restore accessor / behaviors на batch **не** вызываются. Контекст — **тело события** + **`e.Metadata`** (correlation/user никуда не делись).
- **Batch flush:** только DI scope для handler; **без** `ScopeServiceProviderAccessorContext` (не publish-enrich path).
- **Publish из batch handler** — не целевой сценарий; предпочтительно не паблишить. Если нужно — как job (scope + fill headers + ambient); иначе enrich throw / пустые headers. «Хидеры из консьюма батча» сами не появятся.
- `GetRequiredConfiguration`: first matching `IConfiguration` `ImplementationInstance` — ок при одном host registration; кастомный конфиг — через `AddCrossEventBus(configuration, …)`, не last-wins по коллекции.
- `EventBusRetryPolicies` onRetry: `ctx[EventNameKey]` / `HandlerTypeNameKey` — ок; Rabbit/ASB всегда заполняют оба перед execute. `TryGetValue` не делаем (не прод-путь).

---

## Закрыто (проверено в коде)

| # | Суть |
|---|---|
| ✅ #M3 Retry policy context keys | dismissed: Rabbit/ASB always set both Polly context keys before execute; indexer throw only if public API misused without keys |
| ✅ #M8 AddCrossEventBus IConfiguration lookup | dismissed: first instance match fine; host registers one `IConfiguration`; override via explicit `AddCrossEventBus(configuration, …)` |
| ✅ #M9 ASB health-check control test | Positive control: default `UseAzureServiceBus()` registers `HealthCheckService` + `eventbus-azureservicebus-check` |
| ✅ #M7 GenericTypeExtensions arity guard | dismissed: real CLR generic `Type.Name` always has `` `N``; guard for missing backtick is over-defensive, not a production path |
| ✅ #M5 PascalCase formatter internal casing | dismissed: after first uppercased char of a split part, `ToLowerInvariant` is intentional PascalCase normalization (`order-IDs` → `OrderIds`); preserving acronyms not a goal |
| ✅ #H10 Packaged nuspec dependency groups | dismissed: empty `<dependencies>` in git is intentional; CI pack fills via `update-nuspec-action` + `inject-sibling-nuspec-deps.sh` |
| ✅ #H11 IntegrationLog size / IsEnabled | Skip serialize when level disabled; size via `GetByteCount`; serialization failure → size `-1` and omit body, log still written |
| ✅ #H9.2 GetEventKey collision fail-fast | Keep `Type.Name` as key (broker parity); reject second CLR type with same short name on subscribe; FullName migration → TO-DO `#M12` |
| ✅ #H9.1 Subscriptions Clear clears event types | `InMemoryEventBusSubscriptionsManager.Clear()` clears `_eventTypes` with `_handlers` so reuse after dispose has no stale type map |
| ✅ #M4 GetHandlersForEvent empty / snapshot | Missing event → empty sequence; returns `ToArray()` snapshot; registry mutate/read under internal `SemaphoreSlim` (OnEventRemoved raised outside lock) |
| ✅ #H8.3 PublishingFailed recoverable | `RetrieveEventLogsPendingToPublish` includes `PublishingFailed` with `NotPublished` so `PublishEventsThroughEventBus` can retry |
| ✅ #H8.2 ResilientTransaction replay + outbox idempotency | Retry rehydrates rolled-back Unchanged→Added/Modified; `SaveEvent` idempotent by `IntegrationEvent.Id` (PK), not TransactionId |
| ✅ #H8.1 Outbox event-type discovery | Resolve by FullName / short name among `IntegrationEvent` assignable types — not `EndsWith("IntegrationEvent")` |
| ✅ #H5 EventBusService enrich scope | Publish enrich: HTTP `RequestServices` or ambient `ScopeServiceProviderAccessorContext`; never empty `CreateScope` — throw if neither; job fills accessor + ambient |
| ✅ #H5.1 Batch flush no ambient | No `ScopeServiceProviderAccessorContext` on batch flush; bulk ingest only; outbound publish (if any) wraps like a job |
| ✅ #H5.2 Headers restore single only | Single: `HeadersContextEventHandlerBehavior` via `ProcessEventHandlerBehaviours` (logic in behavior); batch: no behaviors — body + `e.Metadata`; ASB parity with Rabbit |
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
- Batch: один endpoint, in-process accumulate; одиночные `AddHandler` не ломаются; inbound headers через `Metadata`, не accessor (см. Принято).
- Consumer breaking — только `docs/BREAKING.md` (пока нет published from→to; первый релиз).
- Library async path соблюдает CA2007; topic/exchange naming — backlog (`TO-DO`).

---

## Приоритет фиксов

_(пусто — релиз `1.0.0` опубликован; открытый backlog → [`TO-DO.md`](TO-DO.md).)_
