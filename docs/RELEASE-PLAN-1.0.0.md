Ниже — **проблемы внутри библиотеки**, по уровню критичности. Аудит по дельте ветки относительно базовой ветки (обычно `master`).

> **Версия:** `1.0.0` · **ветка:** `dev` · **база:** `origin/master` · **дата:** `2026-12-15`
>
> **Релиз (если есть):** https://github.com/denis-peshkov/Cross.EventBus/releases/tag/v1.0.0
>
> **Легенда:** ⬜ open · ✅ done · 🟨 partial / принято · ❌ blocker
>
> **Предыдущий план:** —
>
> Дельта: `origin/master...HEAD` — **26** коммита · **235** файлов · **+18585 / −0**. Open C/H/M/L пустые.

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
- Formatter строит **consumer** endpoint (queue / subscription), не topic/exchange; `SubscriptionClientName` входит в имя consumer endpoint.
- Kebab/Pascal: стиль кусков + configurable separator + optional prefix/suffix; явный `AddHandler(..., endpointName)` важнее formatter.
- Azure Service Bus default subscription выровнен с Rabbit через `DefaultEndpointNameFormatter`.

---

## Закрыто (проверено в коде)

| # | Суть |
|---|---|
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
| ✅ Docs | README, CONTRIBUTING, CHANGELOG, BREAKING, ENDPOINT-NAME-FORMATTER; icon |
| ✅ Branding | `icon.png` / brand assets |

---

## Что в библиотеке уже нормально

- Приложение публикует/подписывается только через facade `Cross.EventBus` (`IEventBus`), не через provider types.
- Default endpoint naming: `{EventName}.{SubscriptionClientName}`; optional per-handler override and `SetEndpointNameFormatter`.
- Consumer breaking — только `docs/BREAKING.md` (пока нет published from→to; первый релиз).

---

## Приоритет фиксов

_(нет open C/H/M/L — product backlog → [`TO-DO.md`](TO-DO.md).)_
