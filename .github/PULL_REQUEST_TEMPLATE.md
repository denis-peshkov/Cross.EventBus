<!-- PR body: short narrative + minimal checklist. English only. -->

## Summary

<!-- What changed and why. Prefix the PR title with BREAKING: when needed. Add "Closes: #0000" if applicable. -->

Closes: #0000

---

## Changes

<!-- Extend `path/to/file.cs` — numbered list; optional scope line at the end. -->

1. …
2. …

**Scope:** N files, ~N lines.

---

## Test plan

<!-- How you verified the change — check off before merge. -->

- [ ] New or updated tests cover the changed behavior
- [ ] `dotnet build Cross.EventBus.slnx` — green locally
- [ ] `dotnet test` on affected `*.Tests` projects — green locally

---

## Risks / notes

<!-- Required for DI registration, transports, outbox, or breaking changes. Otherwise write "N/A". -->

N/A

---

## Checklist

- [ ] I have read and followed [CONTRIBUTING.md](../docs/CONTRIBUTING.md).
- [ ] There is no other open [pull request](https://github.com/denis-peshkov/Cross.EventBus/pulls) for the same fix or feature.
- [ ] **One PR = one feature or one fix** — no unrelated refactors or drive-by formatting.
- [ ] `.editorconfig` respected; no secrets committed.
- [ ] If this PR changes public API or registration, update README / XML docs as needed.
- [ ] If this PR is breaking for NuGet consumers, update [`docs/BREAKING.md`](../docs/BREAKING.md) (nuspec keeps a link, not a duplicate list) and prefix the **PR title** with `BREAKING:`.
- [ ] If this PR touches transports, outbox, or DI registration, the risks are described above and the diff contains no secrets.

---

## AI assistance

- [ ] AI was used to generate or assist with this PR. *Describe briefly what AI helped with and what you manually verified.*

---

**License:** By opening this PR, you agree that contributions are under the [Apache License 2.0](../LICENSE.md).
