Ниже — **проблемы внутри библиотеки**, по уровню критичности. Аудит по дельте ветки относительно базовой ветки (обычно `master`).

> **Версия:** `1.0.0` · **ветка:** `dev` · **база:** `origin/master` · **дата:** `2026-12-14`
>
> **Релиз (если есть):** https://github.com/denis-peshkov/Cross.EventBus/releases/tag/v1.0.0
>
> **Легенда:** ⬜ open · ✅ done · 🟨 partial / принято · ❌ blocker
>
> **Предыдущий план:** —
>
> Дельта: `origin/master...HEAD` — **23** коммита · **226** файлов · **+17807 / −0**. Open: C0 H0 M1 L0.

**CodeRabbit:**
- не запускался.

**PR:** [#1](https://github.com/denis-peshkov/Cross.EventBus/pull/1) (`merge dev into master`).

---

## Критично (безопасность)

---

## Высокий (логика / licensing / auth model)

---

## Средний (противоречия / баги контрактов)

- ⬜ **#M1** Per-handler endpoint name (`AddHandler` overload) — в working tree / Unreleased CHANGELOG; не в `origin/master...HEAD`. Довести до зелёных тестов и включить в `1.0.0` либо вынести из Unreleased.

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
- Default endpoint naming: `{EventName}.{SubscriptionClientName}` (см. README / TO-DO).
- Consumer breaking — только `docs/BREAKING.md` (сейчас пустые versioned sections → initial release).

---

## Приоритет фиксов

1. **#M1** — закрыть per-handler endpoint name (WT) или убрать из Unreleased до ship `1.0.0`.
2. Остальной product backlog — [`TO-DO.md`](TO-DO.md) (sagas / jobs / batch / …).
