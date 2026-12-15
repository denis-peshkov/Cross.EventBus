Ниже — **проблемы внутри библиотеки**, по уровню критичности. Аудит по дельте ветки относительно базовой ветки (обычно `master`).

> **Версия:** `1.0.0` (closed) · **ветка:** `dev` · **база:** `origin/master` · **дата:** `2026-12-15`
>
> **Релиз (если есть):** https://github.com/denis-peshkov/Cross.EventBus/releases/tag/v1.0.0
>
> **Легенда:** ⬜ open · ✅ done · 🟨 partial / принято · ❌ blocker
>
> **Предыдущий план:** —
>
> Дельта: `origin/master...HEAD` — **24** коммита · **228** файлов · **+18093 / −0**. Open C/H/M/L пустые.

**CodeRabbit:**
- не запускался.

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
- Multi-package линия: `Contract` / facade / RabbitMQ / Azure Service Bus / IntegrationEventLog; sibling publish через async CI + local feed bootstrap.
- Shared Cursor rules/skills (вкл. frontend) в .NET-репо — multi-repo consistency.
- Product DX backlog (sagas / jobs / batch / …) живёт в [`TO-DO.md`](TO-DO.md), не в open C/H/M/L этого плана.

---

## Закрыто (проверено в коде)

| # | Суть |
|---|---|
| ✅ #M1 Per-handler endpoint name | `AddHandler(..., endpointName)`; Rabbit/ASB override; README + tests |
| ✅ Facade `AddCrossEventBus` + `AddHandler` | composition API, hosted subscribe, publish через `IEventBus` / enrichers |
| ✅ Transports | RabbitMQ + Azure Service Bus providers; Contract `IEventBusTransport` |
| ✅ Outbox | `IntegrationEventLog` + EF integration path |
| ✅ TFM | `net7.0`–`net11.0` на библиотеках и тестах |
| ✅ Unit tests | Contract / facade / providers / IntegrationEventLog edge + happy paths |
| ✅ Packaging | per-project `config.nuspec`; `update-nuspec-action@v3`; multi-sync / multi-async workflows |
| ✅ Breaking gate | `breaking-gate.yml` + `docs/BREAKING.md` scaffold (пока без versioned From→To) |
| ✅ Repo / CI | branch-policy, backmerge, triage, issue/PR templates, CodeRabbit, GitVersion |
| ✅ Docs | README, CONTRIBUTING, CHANGELOG, BREAKING; icon в README |
| ✅ Branding | `icon.png` / brand assets |

---

## Что в библиотеке уже нормально

- Приложение публикует/подписывается только через facade `Cross.EventBus` (`IEventBus`), не через provider types.
- Default endpoint naming: `{EventName}.{SubscriptionClientName}` (см. README / TO-DO); optional per-handler override.
- Consumer breaking — только `docs/BREAKING.md` (сейчас пустые versioned sections → initial release).

---

## Приоритет фиксов

_(пусто — релиз `1.0.0` опубликован; открытый backlog → [`TO-DO.md`](TO-DO.md).)_
