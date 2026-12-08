# 07 — Execution Roadmap, Quality Gates & Distribution

> Inherits and extends [`testing_and_qa.md`](testing_and_qa.md), [`installer_and_distribution.md`](installer_and_distribution.md), and [`contributing.md`](contributing.md).

---

## 1. Phased Implementation Roadmap (v1.9.0 → v2.0)

| Phase | Scope | Key Deliverables | Exit Gate |
| :--- | :--- | :--- | :--- |
| **Phase 0 (Current)** | **Docs-First & Governance** | `docs/00`–`07`, `ADR-0004`–`0007`, `.agents/rules/` + `AGENTS.md`, Theme A locked. | User approval; `0` code changes; `647/647` tests green. |
| **Phase 1** | **Foundation, CPM & Migration Safety** | `Directory.Packages.props`, `NuGetAudit` in `Directory.Build.props`, `Result<T, AppError>` + `ERROR_CODES`, `IDbContextFactory`, `VersionedSqliteMigrator` v3 (`BackupDatabase` + WAL checkpoint). | `0` warnings; `NuGetAudit` clean; migration integration tests pass. |
| **Phase 2** | **Closed-Loop Engine & FSRS v5** | `IClosedLoopService`, `LearningSignal` persistence, At-Risk promotion/recovery, Listening Lab A-B Loop & Dictation diff service. | Unit & integration tests for Closed-Loop + FSRS v5 pass. |
| **Phase 3** | **6-Hub UI & Design System** | Theme A tokens in `DesignSystem.xaml`, 6 Hubs (`SelectorBar` + Sub-Views), `IScopedPage` lifecycle, `Ctrl+K` Command Palette, 5 UI states, 3 breakpoints, UI Virtualization, 0-Emoji audit. | `winui3-fluent-audit` + `i18n-localization-sync` pass; `0` hardcoded hex. |
| **Phase 4** | **QA, Release Notes & Packaging** | Multi-DPI (`100%–200%`) verification, `release-notes/v2.0.0.md`, Self-Contained `win-x64` + Inno Setup 6 (`LexoraSetup.iss` with Pre-Update SQLite snapshot). | `0` warnings/errors; all tests pass; installer smoke-tested. |

---

## 2. Mandatory Quality Gates

1. **Build Gate**: `dotnet build Lexora.slnx -v q /clp:ErrorsOnly` — **0 Warnings, 0 Errors**, `NuGetAudit` (`NU1902;NU1903;NU1904`) enforced.
2. **Test Gate**: `dotnet test Lexora.slnx --no-build` — **647 / 647** baseline tests (570 Unit + 77 Integration) + new v2.0 tests **100% passing, 0 skipped**.
3. **Architecture & UI Audits**:
   - `.agents/skills/clean-architecture-lint/scripts/lint_architecture.ps1`
   - `.agents/skills/winui3-fluent-audit/scripts/audit_fluent_ui.ps1`
   - `.agents/skills/i18n-localization-sync/scripts/sync_localization.ps1`
4. **Packaging Gate**: `powershell -ExecutionPolicy Bypass -File ./build-installer.ps1 -Version "2.1.0"`.
