# 📚 Lexora Documentation Hub (v2.0)

Welcome to the **Lexora Documentation Portal**. This library contains the Phase 0 Docs-First specifications for **Lexora v2.0** alongside preserved **v1.9.0** reference manuals.

---

## 🚀 Lexora v2.0 Specification Suite (`00`–`07`)

| Document | Domain & Scope |
| :--- | :--- |
| [**00 — Overview & Charter**](00-overview.md) | v2.0 Brownfield charter, 6-Hub vision, and Legacy Docs Inheritance Map. |
| [**01 — Product Requirements**](01-product-requirements.md) | Functional & NFRs: 6 Hubs, Closed-Loop, `Ctrl+K`, Listening Lab, 5 UI states, 0-Emoji. |
| [**02 — Domain & Closed-Loop**](02-domain-and-closed-loop.md) | Domain partitioning, SM-2 & FSRS v5 math, `LearningSignal` & At-Risk flow. |
| [**03 — Architecture & Security**](03-architecture-and-security.md) | Clean Architecture, v1.9.0 Critique mitigations, `Result<T, AppError>`, CPM + `NuGetAudit`. |
| [**04 — Database & Migration**](04-database-and-migration.md) | SQLite WAL, 22 existing tables, `VersionedSqliteMigrator` v3, `BackupDatabase` protocol. |
| [**05 — Design System & UI Spec**](05-design-system-ui-spec.md) | Locked **Theme A (Deep Slate Mica + Academic Cobalt)**, 6 hard technical specs. |
| [**06 — Page-by-Page Blueprint**](06-page-by-page-blueprint.md) | Detailed 6-Hub + `Ctrl+K` layouts across 3 breakpoints & 5 mandatory UI states. |
| [**07 — Roadmap & Quality Gates**](07-roadmap-and-quality-gates.md) | Phase 0–4 plan, 647+ test gate, 0-warning build, Inno Setup 6 distribution. |

---

## 🏛️ Architecture Decision Records (`adr/`)

- [**ADR-0001**](adr/ADR-0001-clean-architecture-dotnet10.md): Clean Architecture & .NET 10
- [**ADR-0002**](adr/ADR-0002-offline-first-sqlite-wal.md): Offline-First SQLite WAL
- [**ADR-0003**](adr/ADR-0003-sm2-spaced-repetition-engine.md): SM-2 Spaced Repetition Engine
- [**ADR-0004**](adr/ADR-0004-six-hub-navigation-and-command-palette.md): Six-Hub Navigation & `Ctrl+K` Command Palette
- [**ADR-0005**](adr/ADR-0005-closed-loop-learning-fsrs-v5.md): Closed-Loop Learning Engine & FSRS v5
- [**ADR-0006**](adr/ADR-0006-result-pattern-error-codes-and-cpm.md): Additive `Result<T, AppError>`, `ERROR_CODES` & CPM/`NuGetAudit`
- [**ADR-0007**](adr/ADR-0007-safe-sqlite-v3-migration-and-dbcontext-factory.md): WAL-Safe SQLite v3 Migration & `IDbContextFactory`

---

## 📖 Legacy v1.9.0 Reference Docs (Inherited)
- [architecture.md](architecture.md) | [api_and_services.md](api_and_services.md) | [database_schema.md](database_schema.md) | [spaced_repetition.md](spaced_repetition.md)
- [user_guide.md](user_guide.md) | [testing_and_qa.md](testing_and_qa.md) | [installer_and_distribution.md](installer_and_distribution.md) | [contributing.md](contributing.md)

---

## 📜 Engineering Rules & Invariants

All developers and autonomous agents must follow [`../.agents/rules/`](../.agents/rules/README.md) and [`../AGENTS.md`](../AGENTS.md).
