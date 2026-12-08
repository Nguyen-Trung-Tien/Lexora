<p align="center">
  <img src="assets/brand/lexora-logo-full-light.png#gh-light-mode-only" alt="Lexora Logo" width="540" />
  <img src="assets/brand/lexora-logo-full-dark.png#gh-dark-mode-only" alt="Lexora Logo" width="540" />
</p>

<h1 align="center">Lexora — Intelligent Vocabulary &amp; Grammar Manager</h1>

<p align="center">
  <strong>High-performance, offline-first English learning &amp; spaced repetition desktop application for Windows 11</strong><br>
  <em>Built with C# 13 / .NET 10 • WinUI 3 (Windows App SDK) • Clean Architecture • SQLite WAL &amp; EF Core 10 • Inno Setup 6</em>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2011%20%7C%2010-0078D4?style=flat-square&logo=windows11&logoColor=white" alt="Platform" />
  <img src="https://img.shields.io/badge/Framework-.NET%2010.0-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/UI-WinUI%203%20Windows%20App%20SDK-0078D4?style=flat-square&logo=windows&logoColor=white" alt="WinUI 3" />
  <img src="https://img.shields.io/badge/Architecture-Clean%20Architecture-107C41?style=flat-square" alt="Clean Architecture" />
  <img src="https://img.shields.io/badge/Database-SQLite%20WAL%20%2F%20EF%20Core%2010-003B57?style=flat-square&logo=sqlite&logoColor=white" alt="SQLite" />
  <img src="https://img.shields.io/badge/Version-2.1.0-0078D4?style=flat-square" alt="Version" />
  <img src="https://img.shields.io/badge/Tests-725%2F725%20Passed-2EA44F?style=flat-square" alt="Tests" />
  <img src="https://img.shields.io/badge/Installer-Inno%20Setup%206-FF8C00?style=flat-square" alt="Inno Setup" />
  <img src="https://img.shields.io/badge/License-MIT-blue?style=flat-square" alt="License" />
</p>

<p align="center">
  <img src="assets/brand/windows-desktop-mockup.jpg" alt="Lexora Windows Desktop Interface Mockup" width="920" style="border-radius: 8px; box-shadow: 0 8px 32px rgba(0,0,0,0.2);" />
</p>

---

## 📖 Table of Contents

- [✨ Overview & 6-Hub Feature Matrix](#-overview--6-hub-feature-matrix)
- [🏛️ Clean Architecture & System Design](#-clean-architecture--system-design)
- [🧠 Spaced Repetition Algorithm (SM-2 & FSRS v5)](#-spaced-repetition-algorithm-sm-2--fsrs-v5)
- [⌨️ Keyboard Shortcuts](#-keyboard-shortcuts)
- [🚀 Quick Start Guide](#-quick-start-guide)
  - [Prerequisites](#prerequisites)
  - [1-Command Verification Gate](#1-command-verification-gate)
  - [Launching the Application](#launching-the-application)
- [📦 Packaging & Distribution](#-packaging--distribution)
- [📂 Repository Structure](#-repository-structure)
- [📚 Documentation Library](#-documentation-library)
- [📜 Engineering Rules & Guidelines](#-engineering-rules--guidelines)
- [🤝 Contributing & License](#-contributing--license)

---

## ✨ Overview & 6-Hub Feature Matrix

**Lexora v2.1.0** is an enterprise-grade, offline-first personal English learning platform engineered specifically for Windows 11/10 desktop environments. Combining cognitive science (the Ebbinghaus forgetting curve, SuperMemo SM-2, and FSRS v5) with a streamlined **6-Hub Fluent 2 Workspace**, Lexora empowers learners to master TOEIC, IELTS, and VSTEP vocabulary and grammar with measurable long-term retention.

### 🌟 6-Hub Workspace Architecture

| Hub | Scope & Views | Key Capabilities |
| :--- | :--- | :--- |
| 🎯 **Hub 1 — Command Center** | `DashboardPage` | Asymmetric `7:5` Bento Grid, 365-day activity heatmap, streak counters (`tabular-nums`), 7/14-day workload forecast, and **Closed-Loop Learning Engine** At-Risk queue. |
| 📚 **Hub 2 — Lexicon Workspace** | `LexiconWorkspacePage` (`Dictionary`, `KnowledgeGraph`, `LearningStorage`, `Homophones`) | Unified `SelectorBar` hosting `38:62` Master-Detail Dictionary, Semantic Knowledge Graph, Custom Notebooks, Sound-Alike Clusters, RFC-4180 CSV/JSON/Anki import (20 MB limit), and `FileSystemGuard`. |
| 🧠 **Hub 3 — SRS & Smart Review** | `ReviewPage` (Focus Mode) | Dual **SM-2 & FSRS v5** scheduling, distraction-free Focus Mode (`200ms` sidebar collapse), 3D Composition flashcard flip (`260ms` Spring), undo stack (`Ctrl+Z`), and Speed Blitz. |
| 📝 **Hub 4 — Practice Arena** | `PracticeArenaPage` (`Review`, `Test`, `ListeningLab`) | 4-Mode Quiz, CAT Adaptive Testing, **Exam Simulation** with checkpoint recovery, and **Listening Lab** (`0.75x–1.25x` presets, **A-B Loop**, Levenshtein dictation diff). |
| 📐 **Hub 5 — Grammar & Context** | `GrammarPage`, `PhrasesPage`, `MemoryTipsPage` | Bilingual structural formulas, common mistake callouts, situational dialogues, and exam mnemonics that emit `LearningSignal`s on mistakes. |
| 🗺️ **Hub 6 — Roadmap & System** | `RoadmapPage`, `SettingsPage`, `HelpPage` | Adaptive TOEIC/IELTS/VSTEP serpentine Bézier pathways, Data Health Center, SQLite WAL online backup/restore (16-byte header check), `DpapiSecretStore`, Release Notes, and GitHub Auto-Update. |

### 🚀 v2.0 Platform & Engineering Highlights

| Capability | Technical Highlights |
| :--- | :--- |
| ✨ **Progressive Boot Splash** | Borderless `480 × 300` Mica `SplashWindow` with pre-read theme preferences (zero white flash), `IProgress<BootProgress>` stages, and `180ms` cross-fade into `MainWindow`. |
| 🎞️ **60fps Composition Motion** | Centralized `MotionTokens` & `CompositionMotion` running on the WinUI 3 Composition thread (Hub transitions, Bento stagger, 3D flip, Connected Animation, Spring press, Shimmer), respecting `UISettings.AnimationsEnabled`. |
| ⚡ **Command Palette & Single-Instance** | Global `Ctrl+K` Command Palette (`CommandSearchService`) + OS-level Single-Instance Lock (`AppInstance` + named Mutex) restoring the active window cleanly. |
| 🔒 **Supply Chain & i18n Parity** | Central Package Management (`Directory.Packages.props`), `NuGetAudit` CVE checks, `TreatWarningsAsErrors=true`, `IErrorMessageLocalizer`, and 1,708 synchronized `vi-VN` ↔ `en-US` keys. |

---

## 🏛️ Clean Architecture & System Design

Lexora enforces strict architectural boundaries following **Clean Architecture** and **Domain-Driven Design (DDD)** (verified automatically by both `lint_architecture.ps1` and Reflection-based `CleanArchitectureBoundaryTests`):

```mermaid
graph TD
    UI["Lexora.Presentation<br/>(WinUI 3 / Windows App SDK / MVVM / Composition Motion)"]
    APP["Lexora.Application<br/>(Use Cases / DTOs / SM-2 & FSRS v5 / Closed-Loop Engine)"]
    DOM["Lexora.Domain<br/>(Entities / Value Objects / Enums / AppError / Contracts)"]
    INFRA["Lexora.Infrastructure<br/>(EF Core 10 / SQLite WAL / DPAPI / Backups)"]

    UI -->|Consumes Use Cases & DTOs| APP
    UI -.->|Wires DI Container| INFRA
    INFRA -->|Implements Ports & Repositories| APP
    INFRA -->|Maps & Persists Entities| DOM
    APP -->|Coordinates Business Logic| DOM
```

### Layer Responsibility Matrix

1. **`Lexora.Domain`** (`net10.0`):
   - Pure domain models: `Word`, `WordMeaning`, `ExampleSentence`, `Topic`, `ExamTag`, `ReviewCard`, `StudySession`, `StudyLog`, `GrammarRule`, `GrammarExample`, `UserStreak`, `StudyRoadmap`, `LearningSignal`, `ItemCalibration`.
   - `Result<T, AppError>` and standardized `ErrorCodes`.
   - Zero ORM, SQLite, or UI framework dependencies.

2. **`Lexora.Application`** (`net10.0`):
   - Dual **SM-2** (`Sm2SpacedRepetitionEngine`) and **FSRS v5** (`FsrsSpacedRepetitionEngine`) schedulers, `ClosedLoopService`, `CommandSearchService`, `AudioPlaybackState`, and CAT Adaptive Quiz services.
   - Thread-safe, atomic single-commit business transactions via `IUnitOfWork`.

3. **`Lexora.Infrastructure`** (`net10.0`):
   - EF Core 10 with SQLite WAL mode (`LexoraDbContext`), `SqlitePragmaConnectionInterceptor`, and non-destructive `VersionedSqliteMigrator` with `PRAGMA quick_check` pre-migration `.bak` snapshots.
   - Security hardening: `FileSystemGuard` (path traversal defense, 20 MB import ceiling, 16-byte SQLite header check) and `DpapiSecretStore`.

4. **`Lexora.Presentation`** (`net10.0-windows10.0.26100.0`):
   - WinUI 3 / Windows App SDK desktop client with `MicaBackdrop (BaseAlt)` and Deep Slate Mica + Academic Cobalt design tokens.
   - MVVM powered by `CommunityToolkit.Mvvm` (C# 13 partial properties) with isolated DI scopes per page (`IScopedPage`).
   - Dynamic theme switching (`ThemeService`) and real-time bilingual localization (`vi-VN` ↔ `en-US`).

> [!IMPORTANT]
> The Presentation layer (Views and ViewModels) **MUST NEVER** directly execute EF Core queries or reference `LexoraDbContext`. All interactions flow through Application service abstractions.

---

## 🧠 Spaced Repetition Algorithm (SM-2 & FSRS v5)

Lexora supports both **SuperMemo SM-2** and **FSRS v5** scheduling engines:

$$EF' = \max\left(1.3,\; EF + \left(0.1 - (4 - q) \cdot (0.08 + (4 - q) \cdot 0.02)\right)\right)$$

$$Interval(n) = \begin{cases} 1 \text{ day}, & n = 1 \\ 6 \text{ days}, & n = 2 \\ \lceil Interval(n - 1) \cdot EF' \rceil, & n > 2 \end{cases}$$

- **Rating Scale**: *Again (`0`/`1`)*, *Hard (`2`)*, *Good (`3`)*, *Easy (`4`)*.
- **Ease Factor Floor**: Guaranteed $EF \ge 1.3$ to prevent cards from falling into inescapable review traps.
- **Lapse Reset & Closed-Loop Signals**: Rating *Again* resets repetitions to `0`, schedules the next review for `1` day, and emits `LearningSignal`s for targeted remediation.

---

## ⌨️ Keyboard Shortcuts

| Shortcut | Action | Scope |
| :--- | :--- | :--- |
| <kbd>Ctrl</kbd> + <kbd>1</kbd> | Navigate to **Hub 1: Command Center** | Global |
| <kbd>Ctrl</kbd> + <kbd>2</kbd> | Navigate to **Hub 2: Lexicon Workspace** | Global |
| <kbd>Ctrl</kbd> + <kbd>3</kbd> | Navigate to **Hub 3: SRS & Smart Review** | Global |
| <kbd>Ctrl</kbd> + <kbd>4</kbd> | Navigate to **Hub 4: Practice Arena** | Global |
| <kbd>Ctrl</kbd> + <kbd>5</kbd> | Navigate to **Hub 5: Grammar & Context** | Global |
| <kbd>Ctrl</kbd> + <kbd>6</kbd> | Navigate to **Hub 6: Roadmap & System** | Global |
| <kbd>Ctrl</kbd> + <kbd>K</kbd> / <kbd>Ctrl</kbd> + <kbd>F</kbd> | Open **Global Command Palette** | Global |
| <kbd>Ctrl</kbd> + <kbd>T</kbd> | Toggle **Light / Dark Theme** | Global |
| <kbd>F1</kbd> / <kbd>Ctrl</kbd> + <kbd>H</kbd> | Open **Help & Guide** | Global |
| <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>D</kbd> | Open **Pronunciation & Listening Lab** | Global |
| <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>R</kbd> | Start **Spaced Review Session** | Global |
| <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>P</kbd> | Open **Conversation Phrases** | Global |
| <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>M</kbd> | Open **Memory Tips** | Global |
| <kbd>Esc</kbd> | Close Active Overlay / Dialog | Global |
| <kbd>F5</kbd> | Refresh Active Hub Data | Dashboard / Lexicon |
| <kbd>Ctrl</kbd> + <kbd>N</kbd> | Add New Entry | Lexicon / Grammar / Homophones / Memory Tips |
| <kbd>Ctrl</kbd> + <kbd>E</kbd> | Edit Selected Entry | Lexicon / Grammar |
| <kbd>Delete</kbd> / <kbd>Ctrl</kbd> + <kbd>D</kbd> | Delete Selected Entry | Lexicon / Grammar |
| <kbd>Ctrl</kbd> + <kbd>I</kbd> | Open **Smart Import** | Lexicon |
| <kbd>Ctrl</kbd> + <kbd>P</kbd> | Start **Grammar Practice Mode** | Grammar Hub |
| <kbd>Space</kbd> / <kbd>Enter</kbd> | Flip Flashcard / Submit | Review & Practice Arena |
| <kbd>1</kbd> / <kbd>2</kbd> / <kbd>3</kbd> / <kbd>4</kbd> *(or NumPad)* | Rate Card (*Again*, *Hard*, *Good*, *Easy*) | Review Hub |
| <kbd>1</kbd>–<kbd>4</kbd> or <kbd>A</kbd>–<kbd>D</kbd> | Select Multiple-Choice Option | Practice Arena |
| <kbd>Ctrl</kbd> + <kbd>Z</kbd> | Undo Last Card Rating | Review Hub |
| <kbd>U</kbd> / <kbd>Alt</kbd> + <kbd>U</kbd> | Play UK Pronunciation | Review Hub |
| <kbd>S</kbd> / <kbd>Alt</kbd> + <kbd>S</kbd> | Play US Pronunciation | Review Hub |
| <kbd>R</kbd> | Toggle Hint | Review Hub |

---

## 🚀 Quick Start Guide

### Prerequisites

- **OS**: Windows 10 (Version 1809+, Build 17763) or Windows 11 (Recommended).
- **SDK**: [.NET 10 SDK (v10.0+)](https://dotnet.microsoft.com/download/dotnet/10.0).
- **Tooling**: Visual Studio 2022 (v17.10+) / VS Code with C# Dev Kit.
- **Installer Compiler** *(Optional)*: [Inno Setup 6](https://jrsoftware.org/isdl.php).

### 1-Command Verification Gate

```powershell
# 1. Clone repository
git clone https://github.com/Nguyen-Trung-Tien/Lexora.git
cd Lexora

# 2. Run full verification gate (0-warning build, NuGet CVE audit, i18n parity, Clean Architecture lint, all 700 tests)
powershell -ExecutionPolicy Bypass -File ./scripts/verify.ps1
```

### Launching the Application

```powershell
# 1-command preflight + build + launch WinUI 3 desktop app
powershell -ExecutionPolicy Bypass -File ./scripts/dev.ps1
```

---

## 📦 Packaging & Distribution

Lexora provides an automated build and packaging pipeline using **Inno Setup 6** for generating a standalone, self-contained Windows x64 installer:

```powershell
# Run automated packaging pipeline (Tests -> Self-contained win-x64 publish -> Inno Setup 6 compilation)
powershell -ExecutionPolicy Bypass -File ./build-installer.ps1 -Version "2.1.0"
```

### Installer Characteristics
- **Output Artifact**: `publish/installer/Lexora-Setup-v2.1.0.exe` (`77.86 MB`).
- **Self-Contained Deployment**: Includes .NET 10 runtime and Windows App SDK binaries; runs out-of-the-box without requiring runtime installations on client machines.
- **User Data Retention**: Upgrading or uninstalling preserves study progress and the SQLite database (`%LocalAppData%\Lexora\data\lexora.db`).
- **Silent Deployment**: Supports `/SILENT` and `/VERYSILENT` command-line switches.

---

## 📂 Repository Structure

```text
Lexora/
├── .agents/                        # AI Agent rules (01-08), personas, and executable skills
├── .github/workflows/              # CI/CD pipelines (agent-quality-gate.yml, changelog-enforcer.yml)
├── assets/                         # Brand logos, icons, and seed vocabulary/grammar data
├── changelog/                      # Keep-a-Changelog unreleased & archived fragments
├── docs/                           # v2.0 specifications (00-07), ADRs, and reference manuals
│   └── adr/                        # Architecture Decision Records (ADR-0001..0007)
├── installer/                      # Inno Setup 6 compiler script (LexoraSetup.iss) & wizard branding
├── release-notes/                  # User-facing Markdown release notes (v1.7.0..v2.0.0)
├── scripts/                        # 1-command developer & CI scripts (dev.ps1, verify.ps1, preflight.ps1)
├── src/
│   ├── Lexora.Domain/              # Pure business entities, enums, AppError, repository contracts
│   ├── Lexora.Application/         # SM-2 & FSRS v5, Closed-Loop, AudioPlaybackState, DTOs, services
│   ├── Lexora.Infrastructure/      # EF Core 10, SQLite WAL, VersionedSqliteMigrator, DPAPI, backups
│   └── Lexora.Presentation/        # WinUI 3 6-Hub UI, SplashWindow, Motion/ Composition engine, ViewModels
├── tests/
│   ├── Lexora.Tests.Unit/          # 614 Unit tests (SM-2, FSRS, Closed-Loop, Audio, ViewModels, Architecture)
│   └── Lexora.Tests.Integration/   # 86 Integration tests (SQLite WAL concurrency, v1.9->v2.0 migration, CRUD)
├── AGENTS.md                       # Developer & AI Agent development guidelines
├── CHANGELOG.md                    # Version changelog history
├── Directory.Build.props           # Global solution version (2.0.0), TreatWarningsAsErrors & NuGetAudit
├── Directory.Packages.props        # Central Package Management (CPM)
├── PROGRESS.md                     # Development & optimization benchmark log
├── build-installer.ps1             # Automated self-contained x64 packaging script
└── Lexora.slnx                     # Visual Studio solution file
```

---

## 📚 Documentation Library

### Lexora v2.0 Specifications & ADRs
- 🗺️ [**00 — Overview & Docs Index**](docs/00-overview.md)
- 📋 [**01 — Product Requirements**](docs/01-product-requirements.md)
- 🧠 [**02 — Domain & Closed-Loop Learning**](docs/02-domain-and-closed-loop.md)
- 🏛️ [**03 — Architecture & Security**](docs/03-architecture-and-security.md)
- 🗄️ [**04 — Database & Zero-Data-Loss Migration**](docs/04-database-and-migration.md)
- 🎨 [**05 — Design System & Fluent 2 UI Spec**](docs/05-design-system-ui-spec.md)
- 📐 [**06 — Page-by-Page Blueprint (6 Hubs)**](docs/06-page-by-page-blueprint.md)
- 🚀 [**07 — Roadmap & Quality Gates**](docs/07-roadmap-and-quality-gates.md)
- 📜 [**Architecture Decision Records (ADR-0001..0007)**](docs/adr/ADR-0001-clean-architecture-dotnet10.md)

### Reference Manuals
- 📖 [**User Guide & Learning Manual**](docs/user_guide.md)
- 🏗️ [**Architecture & System Design**](docs/architecture.md)
- 🔌 [**Application Services & API Reference**](docs/api_and_services.md)
- 💾 [**Database Schema & Persistence**](docs/database_schema.md)
- 🔁 [**Spaced Repetition (SM-2) Specifications**](docs/spaced_repetition.md)
- 🧪 [**Testing & Quality Assurance Guide**](docs/testing_and_qa.md)
- 📦 [**Installer & Distribution Guide**](docs/installer_and_distribution.md)
- 🤝 [**Contributing Guidelines**](docs/contributing.md)

---

## 📜 Engineering Rules & Guidelines

All contributors and autonomous agents must follow the repository invariants:
- 🏛️ [**Rule 01: Clean Architecture & Boundaries**](.agents/rules/01-clean-architecture.md)
- 💻 [**Rule 02: C# 13 & .NET 10 Coding Standards**](.agents/rules/02-csharp-dotnet-standards.md)
- 🎨 [**Rule 03: WinUI 3 & Fluent UI/UX Guidelines**](.agents/rules/03-winui3-fluent-design.md)
- 🔒 [**Rule 04: Security & Data Protection Invariants**](.agents/rules/04-security-and-data-protection.md)
- 🧠 [**Rule 05: Spaced Repetition (SM-2) Integrity**](.agents/rules/05-spaced-repetition-sm2.md)
- 🧪 [**Rule 06: Testing & Quality Gate Protocols**](.agents/rules/06-testing-and-verification.md)
- ⚡ [**Rule 07: AI Agent Token Optimization & Precision**](.agents/rules/07-agent-token-efficiency-and-accuracy.md)
- 📋 [**Rule 08: Release Notes & Version Documentation**](.agents/rules/08-release-notes-and-versioning.md)

---

## 🤝 Contributing & License

Contributions are welcome! Please read [Contributing Guidelines](docs/contributing.md) and submit pull requests to our GitHub repository.

Developed by **Lexora Team**. Distributed under the [MIT License](https://opensource.org/licenses/MIT).
