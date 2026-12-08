# ADR-0006: Additive `Result<T, AppError>`, i18n `ERROR_CODES` & Central Package Management

- **Status**: Accepted
- **Date**: 2026-12-08
- **Authors**: Lexora Architecture Team
- **Deciders**: Project Owner & Architecture Board

## Context & Problem Statement
1. Exceptions for recoverable domain/IO errors (e.g., locked SQLite, >20MB import, offline TTS) risk inconsistent UI feedback and non-localized messages.
2. NuGet package versions are scattered across 6 `.csproj` files without `Directory.Packages.props` or `NuGetAudit` CVE enforcement.

## Decision Drivers
- Preserve 100% compatibility with the 647 existing unit/integration tests.
- Enforce bilingual (`vi-VN` $\leftrightarrow$ `en-US`) error reporting and supply-chain security.

## Considered Options
1. **Additive `Result<T, AppError>` + `ERROR_CODES` for v2.0/new boundaries + CPM & `NuGetAudit`**
2. Immediate breaking rewrite of all existing service interfaces to `Result<T, AppError>`

## Decision Outcome
Chosen option: **"Additive `Result<T, AppError>` + `ERROR_CODES` + CPM & `NuGetAudit`"**, because it guarantees zero breakage to the 647 existing tests while standardizing all v2.0 flows and enforcing `NuGetAuditMode=all`, `NuGetAuditLevel=moderate` (fail on `NU1902;NU1903;NU1904`).

### Positive Consequences
- Clean mapping from `AppError.Code` to `LocalizationService` keys (`vi-VN` / `en-US`) and the 5 mandatory UI states.
- Centralized dependency versions in `Directory.Packages.props`.

### Negative Consequences / Trade-offs
- Temporary coexistence of exception-based legacy methods and `Result<T, AppError>` v2.0 methods during incremental refactoring.

## Compliance & Verification
- `dotnet build Lexora.slnx` with `NuGetAudit` enabled and `i18n-localization-sync` script.
