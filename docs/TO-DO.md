# Cross.EventBus — open backlog (`TO-DO`)

**Id high-water:** C0 H14 M12 L2

## Критично (безопасность)

---

## Высокий (логика / licensing / auth model)

### H12. Outbox hosted dispatcher
Ядро IEL уже умеет save + `PublishEventsThroughEventBus(transactionId)`, но без фонового publisher события остаются в БД, если хост не вызвал publish после commit. Нужен opt-in `IHostedService` (poll/interval/batch), который забирает pending и публикует через существующий outbox path; README + тесты (успех, сбой брокера → `PublishingFailed`, рестарт).

### H13. Outbox sweep without transactionId
`RetrieveEventLogsPendingToPublish` / publish завязаны на известный `transactionId`. После краша или отложенного recovery id транзакции часто неизвестен — недоставленные `NotPublished` / `PublishingFailed` не подбираются. Нужна выборка (и publish API) pending **без** фильтра по transactionId (с лимитом/порядком), чтобы dispatcher и ручной recover закрывали всю очередь.

### H14. Outbox reclaim stuck InProgress
После `MarkEventAsInProgress` краш хоста оставляет строку в `InProgress` навсегда: она не в pending-выборке и не ретраится. Нужен timeout/reclaim (обратно в retry-eligible состояние) с защитой от двойной публикации при живом publisher; тесты на stale `InProgress`.

---

## Средний (противоречия / баги контрактов)

### M11. IntegrationEventLog not SqlServer-only
`IntegrationEventLogService` жёстко поднимает context через `UseSqlServer(dbConnection)`. Хосты на PostgreSQL / другим EF-провайдером не могут честно разделить connection/transaction с outbox. Привязать options/provider к DbContext приложения (или явный factory), не ломая текущий SQL Server path.

### M12. Event key / GetEventKey → Type.FullName
Два типа в разных namespace с одним именем (`Foo.OrderStarted` и `Bar.OrderStarted`) сейчас дают один ключ `OrderStarted`: вторая подписка падает с `ArgumentException` (`#H9.2`), а не сливается тихо, но разные BC с одинаковыми short name всё равно не поддерживаются. Перевести ключ на `Type.FullName` симметрично в `GetEventKey`, publish, subscribe, Rabbit exchange и ASB topic/Subject; это breaking для существующей topology и отдельно от topic formatter (kebab/prefix). Покрыть `BREAKING.md` и тестами на пару типов с одним short name.

---

## Низкий (техдолг / несогласованности)

### L2. Outbox Published retention cleanup
Успешно опубликованные строки копятся без политики очистки. Опциональный purge/archive по возрасту или статусу `Published` (job или API), документированный opt-in — без влияния на pending/retry.

---

## Принято (осознанный trade-off)

- Первый публикуемый SemVer `1.0.0` с «пустого» `master` (нет stable `v*` tags → baseline `0.0.0` для BREAKING/changelog).
- Multi-package линия: `Contract` / facade / RabbitMQ / Azure Service Bus / IntegrationEventLog; sibling publish через async CI + local feed bootstrap; коридоры sibling до первого publish.
- Shared Cursor rules/skills (вкл. frontend) в .NET-репо — multi-repo consistency.
- Product DX backlog (sagas / jobs / topic formatter / multi-handler queue / Amazon SQS · Kafka · In-Memory / …) живёт в этом файле, не в open C/H/M/L version plan; batch consumers закрыты в дельте первого релиза.
- Formatter строит **consumer** endpoint (queue / subscription), не topic/exchange; `SubscriptionClientName` входит в имя consumer endpoint.
- Kebab/Pascal: стиль кусков + configurable separator + optional prefix/suffix; явный `AddHandler(..., endpointName)` важнее formatter.
- Azure Service Bus default subscription выровнен с Rabbit через `DefaultEndpointNameFormatter`.
- Версия пакета только из CI (`-p:Version=`), без `<Version>` / `PackageId` / NuGet Description·Tags·Readme в csproj.
- CA2007 = error в `.editorconfig`; в production — `.ConfigureAwait(false)` (кроме `Task.Yield`); тесты — CA2007 none.
- `wrap_extends_list_style = chop_if_long` — base/interface list не рубить по умолчанию.
- Batch bucket key = handler|event|group only; один `BatchOptions` на handler+event (первый `GetOrAdd` wins) — без ml/tl/cl в ключе.
- ASB topic/Subject = полное `type.Name` (как Rabbit), не короткое имя без `IntegrationEvent`.
- **Event key = `Type.Name`** (без namespace) для registry / Rabbit exchange / ASB topic+Subject; два разных CLR-типа с одним short name при подписке → `ArgumentException` (не тихий merge). Переход на `FullName` — отдельно в open backlog (не topic formatter).
- Committed `config.nuspec` `<dependencies>` остаются пустыми; pack в CI заполняет groups через `update-nuspec-action` + `inject-sibling-nuspec-deps.sh`.
- `PascalCaseEndpointNameFormatter`: куски с разделителями → первая буква upper, хвост `ToLowerInvariant` (нормальный PascalCase: `order-IDs` → `OrderIds`).
- Topology на **consumer** (первый `Subscribe*`): ASB topic+subscription+subject rule; Rabbit exchange+queue+bind. Отдельного provision job в библиотеке нет.
- ASB `PublishAsync` **не** создаёт topic (в отличие от Rabbit `ExchangeDeclare` на publish): у publisher часто только Send; topic без subscription дропает сообщение; topology — Subscribe / внешний IaC.
- Rabbit (`mandatory` + `BasicReturn` + confirms → throw): страховка unroutable; у ASB эквивалента на `Send` нет — silent drop на стороне брокера.
- **`IHeadersContextAccessor`** = контекст **одного** HTTP-запроса (middleware). Не данные события и не «контекст батча».
- **Publish** разрывает HTTP-цепочку: enricher пишет accessor → `event.Metadata`. Если `CorrelationId == default` — headers metadata не пишутся.
- **Publish enrich scope:** singleton `IEventBus` — (1) HTTP `RequestServices`, (2) ambient `ScopeServiceProviderAccessorContext`, (3) иначе **throw**. Запрещён пустой `CreateScope()` внутри bus.
- **Job / BG без HTTP:** приложение создаёт scope, заполняет `IHeadersContextAccessor`, оборачивает ambient, затем `PublishAsync`.
- **Single-message consume:** `IIntegrationEventHandlerBehavior` (из коробки headers restore) в per-message DI scope; ASB паритет с Rabbit.
- **Batch ≠ headers:** batch = частота/размер flush; auto-restore accessor / behaviors на batch **не** вызываются; контекст — тело + `e.Metadata`.
- **Batch flush:** только DI scope для handler; **без** ambient publish-enrich path.
- **Publish из batch handler** — не целевой сценарий; иначе как job (scope + fill headers + ambient).
- `GetRequiredConfiguration`: first matching `IConfiguration` instance — ок при одном host registration; кастом — явный `AddCrossEventBus(configuration, …)`.
- `EventBusRetryPolicies` onRetry: индексатор context keys ок; Rabbit/ASB всегда заполняют оба перед execute.

---

## [x] Fluent `AddCrossEventBus` + `AddHandler` (подписки при старте)

> API выровнен под эскиз: `AddCrossEventBus(bus => { bus.UseRabbitMq(); … })`, config из host; overload с явным `IConfiguration` — для тестов.

**Зачем:** один composition-time API вместо `AddRabbitMqModule` / `AddAzure…` + `AddQueueModule` + ручного `SubscribeAsync` в Startup. Разработчик объявил handlers — библиотека зарегистрировала в DI и подписала при старте host.

**Ориентир MT:** `AddMassTransit` + `AddConsumer` + `ConfigureEndpoints` (без переноса всей модели MT).

**Эскиз:**
```csharp
services.AddCrossEventBus(bus =>
{
    bus.UseRabbitMq();              // или UseAzureServiceBus() / из EventBusProvider
    bus.AddQueue();                 // enrichers / IQueueService
    // bus.UseOutbox<OrderingContext>();

    bus.AddHandler<OrderStartedIntegrationEvent, OrderStartedHandler>();
    bus.AddHandler<OrderPaidIntegrationEvent, OrderPaidHandler>();
});
```

**Делать:**
- `IEventBusBuilder` + `AddCrossEventBus`;
- `AddHandler<TEvent, THandler>` → DI + descriptor list;
- `IHostedService` (или аналог) на старте вызывает существующий `SubscribeAsync`;
- health checks из builder (без `(configuration, hcBuilder, name)` в каждом вызове);
- сохранить совместимость со старыми `Add*Module` (obsolete или тонкие обёртки);
- README + тесты (регистрация, автоподписка, publish через `IQueueService` / `IEventBus`).

**Критерий готовности:** новый сервис поднимает шину одним блоком без ручного `SubscribeAsync`; старый путь модулей ещё работает; дефолтные имена queue/topic без изменений.

**Зависимости:** база для задач про `EndpointName`, shared queue, formatter, opt-out авто-endpoint.

---

## [ ] Sagas / state machines

**Зачем:** оркестрация долгоживущих процессов с состоянием и корреляцией сообщений (заказ создан → оплачен → отгружен). Сейчас у нас только publish → handler без workflow state.

**Ориентир MT:** saga / state machine, saga repository, корреляция по business key.

**Делать:**
- API регистрации saga / state machine;
- persistence состояния (минимум in-memory + один durable store);
- корреляция входящих событий с экземпляром saga;
- README + тесты на happy path и recover после рестарта.

**Критерий готовности:** можно описать многошаговый процесс, переживать рестарт хоста, принимать события в любом порядке в рамках корреляции.

---

## [ ] Job consumers

**Зачем:** долгие задачи (минуты/часы), где обычный handler с ack «сразу после обработки» не подходит: нужен progress, cancel, контролируемый retry, иногда отдельный job service.

**Ориентир MT:** `IJobConsumer<T>`, job service, progress/cancel.

**Делать:**
- контракт job consumer (start / progress / complete / fault / cancel);
- инфраструктура постановки и выполнения job’ов поверх текущего транспорта;
- README + тесты (успех, retry, cancel).

**Критерий готовности:** приложение может поставить долгую job’у, видеть progress и отменить; короткое integration event по-прежнему идёт через обычный handler.

---

## [x] Batch consumers

**Зачем:** обработка пачкой для bulk/throughput — накопить N сообщений или подождать timeout, затем один вызов handler’а на пачку (меньше round-trip к БД/API).

**Ориентир MT:** `IConsumer<Batch<T>>`, message/time/concurrency limits, optional group-by.

**Делать:**
- контракт batch handler (`IIntegrationEventBatchHandler<T>` или аналог);
- опции: message limit, time limit, concurrency, optional group key;
- доставка пачки с одного endpoint’а;
- README + тесты (полный batch, partial по timeout, group-by если будет).

**Критерий готовности:** handler получает `IReadOnlyList<T>` (или batch-контекст) вместо одиночного события; одиночные handlers не ломаются.

---

## [ ] Несколько handlers → одна очередь

**Зачем:** сгруппировать связанные события на одном endpoint (общий prefetch, проще ops, меньше очередей), как в MT при одинаковом `Endpoint.Name` или ручном `ReceiveEndpoint` + несколько `ConfigureConsumer`.

**Эскиз:**
```csharp
bus.AddHandler<OrderStartedIntegrationEvent, OrderStartedHandler>("ordering");
bus.AddHandler<OrderPaidIntegrationEvent, OrderPaidHandler>("ordering");
```

**Критерий готовности:** оба handler’а читают одну очередь; диспетчеризация по типу/routing key как сейчас; документированы ограничения (retry/middleware на shared endpoint).

---

## [ ] Formatter имени topic / exchange

**Зачем:** сейчас topic/exchange = сырой `eventName` (тип события). Consumer endpoint уже именуется через `IEndpointNameFormatter`; для брокера иногда нужна та же конвенция на **канале** (kebab, prefix окружения/контекста, короткие имена без `IntegrationEvent`).

**Важно:** это **общий контракт** publisher ↔ все subscribers — один и тот же formatter (или явный override) у всех сторон, иначе тишина на шине. Не путать с consumer formatter (локальное имя queue/subscription).

**Ориентир MT:** `IEntityNameFormatter` / message entity name.

**Делать:**
- `ITopicNameFormatter` (или entity-name) + `SetTopicNameFormatter` на builder;
- применять **симметрично** на publish и subscribe (Rabbit exchange + ASB topic);
- выровнять `GetEventKey` / суффикс `IntegrationEvent` между Rabbit и ASB до или вместе с formatter;
- README + тесты (default = нынешнее поведение; kebab/prefix; mismatch publisher/consumer документирован).

**Критерий готовности:** дефолт без изменений; с formatter publish и subscribe сходятся на одно имя topic/exchange; consumer formatter по-прежнему только queue/subscription.

**Не для 1.0.0** — backlog после consumer formatter / выравнивания event key.

---

## [ ] Amazon SQS (SNS+SQS) transport

**Зачем:** publish/subscribe через AWS без Rabbit/ASB — SNS для fan-out, SQS как consumer endpoint (типичная связка SNS→SQS).

**Ориентир MT:** Amazon SQS transport (SNS topics + SQS queues).

**Делать:**
- пакет `Cross.EventBus.Providers.AmazonSqs` (или аналог);
- `UseAmazonSqs` / `UseAmazonSqs(o => …)` на `IEventBusBuilder`;
- реализовать `IEventBusTransport` (publish + subscribe + endpoint name / formatter);
- health check; README + тесты (unit + по возможности integration с LocalStack / emulator).

**Критерий готовности:** host поднимается с `UseAmazonSqs`, publish/subscribe через facade работают; Rabbit/ASB не затронуты.

---

## [ ] Apache Kafka transport

**Зачем:** брокеры на Kafka / Confluent / MSK — topics + consumer groups вместо queue/subscription модели Rabbit/ASB.

**Ориентир MT:** Kafka rider / Confluent consumer.

**Делать:**
- пакет `Cross.EventBus.Providers.Kafka` (или аналог);
- `UseKafka` / `UseKafka(o => …)` на `IEventBusBuilder`;
- реализовать `IEventBusTransport` (produce + consume, mapping event → topic, consumer group ↔ endpoint);
- README + тесты (unit + Testcontainers / embedded где уместно).

**Критерий готовности:** host с `UseKafka` публикует и обрабатывает integration events через facade; имена topic/consumer group документированы относительно formatter’ов.

---

## [ ] In-Memory transport

**Зачем:** тесты и single-process сценарии без брокера — быстрый publish → handler в том же процессе.

**Ориентир MT:** InMemory transport / loopback.

**Делать:**
- пакет или модуль в Contract/facade (`UseInMemory`);
- реализовать `IEventBusTransport` без сети (sync/async dispatch в том же process);
- README + тесты (publish → handler, несколько handlers, batch если применимо).

**Критерий готовности:** `AddCrossEventBus(bus => bus.UseInMemory())` проходит unit/integration без внешнего брокера; не путать scope с durable outbox.

---

## [ ] Режим «не создавать авто-endpoint» (opt-in / advanced)

**Зачем:** исключить handler из автоподписки при старте, когда endpoint настраивается вручную или слушать из этого процесса не нужно. В MT: `ExcludeFromConfigureEndpoints()`.

**Важно:** «зарегистрировать в DI, но не слушать» — редкий кейс; по умолчанию `AddHandler` = DI **и** подписка. Отдельный флаг только если появится реальный сценарий (общий module + host решает слушать или нет / ручной endpoint).

**Эскиз (если понадобится):**
```csharp
bus.AddHandler<TEvent, THandler>(o => o.Subscribe = false);
// или bus.AddHandlerOnly<TEvent, THandler>();
```

**Критерий готовности:** дефолт — автоподписка; opt-out покрыт тестом; в README написано, когда это нужно (и когда не нужно).
