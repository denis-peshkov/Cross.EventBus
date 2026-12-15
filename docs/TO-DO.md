# Cross.EventBus — open backlog (`TO-DO`)

**Id high-water:** C0 H0 M2 L0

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
- Multi-package линия: `Contract` / facade / RabbitMQ / Azure Service Bus / IntegrationEventLog; sibling publish через async CI + local feed bootstrap.
- Shared Cursor rules/skills (вкл. frontend) в .NET-репо — multi-repo consistency.
- Product DX backlog (sagas / jobs / topic formatter / multi-handler queue / Amazon SQS · Kafka · In-Memory / …) живёт в этом файле, не в open C/H/M/L version plan; batch consumers закрыты в `RELEASE-PLAN-1.0.0`.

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
