# ADR-0005: Closed-Loop Learning Engine & FSRS v5 Integration

- **Status**: Accepted
- **Date**: 2026-12-08
- **Authors**: Lexora Architecture Team
- **Deciders**: Project Owner & Architecture Board

## Context & Problem Statement
In v1.9.0, mistakes made in Quiz, CAT Adaptive Tests, Listening Lab Dictation, or Grammar Drills were logged in isolated module statistics without feeding back into the Spaced Repetition queue.

## Decision Drivers
- Create a closed-loop study cycle where every practice mistake strengthens future recall.
- Persist weakness signals offline in SQLite so At-Risk status survives app restarts.

## Considered Options
1. **Persist `LearningSignals` + FSRS v5 fields (`Stability`, `Difficulty`, `Lapses`, `IsAtRisk`) in SQLite**
2. Compute At-Risk dynamically in-memory from `StudyLogs` only

## Decision Outcome
Chosen option: **"Persist `LearningSignals` + FSRS v5 fields in SQLite"**, because in-memory derivation cannot capture cross-module context (e.g., Listening Lab Dictation diffs < 70% or Grammar drill errors) or survive restarts deterministically.

### Positive Consequences
- Enables the `Command Center` At-Risk widget and prioritized `SRS & Smart Review` recovery queues.
- Supports atomic `IUnitOfWork.SaveChangesAsync` commits.

### Negative Consequences / Trade-offs
- Requires a non-destructive `VersionedSqliteMigrator` v3 schema upgrade.

## Compliance & Verification
- Verified via Closed-Loop & FSRS v5 unit/integration tests and `sm2-algorithm-verify`.
