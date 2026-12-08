# 00 — Lexora v2.0 Overview & Brownfield Upgrade Charter

> **Status:** Phase 0 (Docs-First Specification) | **Baseline:** Lexora v1.9.0 (`647 / 647` tests passing) | **Target:** Lexora v2.0

---

## 1. Project Identity & Topology

| Dimension | Specification |
| :--- | :--- |
| **Repo Mode** | `BROWNFIELD_UPGRADE` (Preserves 4-layer Clean Architecture & 647 existing tests) |
| **Desktop Topology** | `LOCAL_EMBEDDED` (Offline-first EF Core 10 + SQLite WAL + Background Workers) |
| **Tech Stack** | `C# 13 / .NET 10 LTS` + `WinUI 3 (Windows App SDK 2.4.0)` + `CommunityToolkit.Mvvm` + `EF Core 10.0.12` + `Inno Setup 6` |
| **Role & Access** | `SINGLE_OWNER`, `STANDARD_USER` (no elevation required at runtime) |
| **Localization** | `vi-VN` (default) $\leftrightarrow$ `en-US` with instant hot-switch |
| **Packaging** | Self-Contained `win-x64` + Inno Setup 6 with Pre-Update SQLite Snapshot |

---

## 2. Core Objectives of v2.0 Upgrade

Lexora v2.0 evolves from a 15+ page feature collection into a **6-Hub Closed-Loop Learning Workstation**:

1. **6-Hub Navigation Consolidation**: Eliminate navigation overload by organizing all learning workflows into 6 coherent Hubs backed by `SelectorBar` sub-views and modular UserControls:
   - **Hub 1: Command Center** (`Dashboard`)
   - **Hub 2: Lexicon Workspace** (`Vocabulary Master-Detail` + `Knowledge Graph` + `Learning Storage` + `Homophones`)
   - **Hub 3: SRS & Smart Review** (`Focus Mode` — SM-2 & FSRS v5)
   - **Hub 4: Practice Studio** (`4-Mode Quiz` + `CAT Adaptive Test` + `Listening Lab` + `Exam Simulation`)
   - **Hub 5: Grammar & Context** (`Grammar` + `Phrases` + `Memory Tips`)
   - **Hub 6: Roadmap & System** (`Exam Roadmap` + `Data Health Center` + `Backup/Import/Export` + `Settings & Help`)
2. **Closed-Loop Learning Engine**: Automatically capture mistakes from Quiz, CAT, Listening Lab, and Grammar into an **At-Risk** queue and adjust **FSRS v5** scheduling priorities.
3. **Global Command Palette (`Ctrl+K`)**: Unified omnibox for instant vocabulary lookup, Hub/sub-view jumping, and system commands.
4. **Listening Lab & Phrases Upgrade**: Playback speed control (`0.75x–1.25x`), **A-B Loop** segment replay, and visual Dictation diff scoring.
5. **Enterprise Desktop Polish**: 5 mandatory UI states, UI Virtualization for lists $> 50$ items, **0-Emoji** (`Segoe Fluent Icons` only), `Result<T, AppError>` + i18n `ERROR_CODES`, `CancellationToken` for all background tasks, `Directory.Packages.props` + `NuGetAudit`, and Single-Instance Lock.

---

## 3. Legacy Documentation Inheritance Map

To ensure zero knowledge loss from v1.9.0, all legacy documents in `docs/` are mapped into the v2.0 `00–07` suite while remaining available as historical reference:

| Legacy Document (v1.9.0) | Primary v2.0 Target(s) | Inheritance Scope |
| :--- | :--- | :--- |
| [`architecture.md`](architecture.md) | [`03-architecture-and-security.md`](03-architecture-and-security.md) | 4-layer Clean Architecture, DI scopes, ViewModel partial pattern |
| [`api_and_services.md`](api_and_services.md) | [`03-architecture-and-security.md`](03-architecture-and-security.md), [`02-domain-and-closed-loop.md`](02-domain-and-closed-loop.md) | Service contracts, DTOs, `Result<T, AppError>` additions |
| [`database_schema.md`](database_schema.md) | [`04-database-and-migration.md`](04-database-and-migration.md) | 22 existing `DbSet` tables, WAL PRAGMAs, cascade rules + v3 migration |
| [`spaced_repetition.md`](spaced_repetition.md) | [`02-domain-and-closed-loop.md`](02-domain-and-closed-loop.md) | SM-2 math, $EF \ge 1.3$ floor, streak rules + FSRS v5 & Closed-Loop |
| [`user_guide.md`](user_guide.md) | [`01-product-requirements.md`](01-product-requirements.md), [`06-page-by-page-blueprint.md`](06-page-by-page-blueprint.md) | Learner workflows, shortcuts, import/export, exam prep |
| [`testing_and_qa.md`](testing_and_qa.md) | [`07-roadmap-and-quality-gates.md`](07-roadmap-and-quality-gates.md) | Unit vs Integration test taxonomy (647 baseline) & CI gates |
| [`installer_and_distribution.md`](installer_and_distribution.md) | [`07-roadmap-and-quality-gates.md`](07-roadmap-and-quality-gates.md) | Self-contained `win-x64`, Inno Setup 6, Pre-Update snapshot |
| [`contributing.md`](contributing.md) | [`07-roadmap-and-quality-gates.md`](07-roadmap-and-quality-gates.md), [`../AGENTS.md`](../AGENTS.md) | Git workflow, changelog fragments, coding & PR standards |
| [`adr/ADR-0001..0003`](adr/) | [`adr/ADR-0001..0007`](adr/) | Preserved intact; extended with `ADR-0004` through `ADR-0007` |
