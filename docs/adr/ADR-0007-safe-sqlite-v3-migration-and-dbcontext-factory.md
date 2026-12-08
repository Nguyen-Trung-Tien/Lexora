# ADR-0007: WAL-Safe SQLite v3 Migration & `IDbContextFactory` Concurrency

- **Status**: Accepted
- **Date**: 2026-12-08
- **Authors**: Lexora Architecture Team
- **Deciders**: Project Owner & Architecture Board

## Context & Problem Statement
Codebase audit of v1.9.0 revealed two persistence risks:
1. `VersionedSqliteMigrator.TryCreatePreMigrationBackup` uses `File.Copy` on an open WAL database, which can omit uncheckpointed `-wal` frames.
2. Long-lived ViewModel `LexoraDbContext` scopes plus `Cache=Shared` in the connection string increase lock contention with background workers (Audio Cache, FSRS analytics, Auto-Backup).

## Decision Drivers
- Zero data loss on `lexora.db` upgrade from v1.9.0 to v2.0.
- Eliminate SQLite `SQLITE_BUSY` lock contention under concurrent background work.

## Considered Options
1. **Online `SqliteConnection.BackupDatabase` + `PRAGMA wal_checkpoint(TRUNCATE)` before v3 migration, remove `Cache=Shared`, and use `IDbContextFactory` for background workers**
2. Keep `File.Copy` and `Cache=Shared`

## Decision Outcome
Chosen option: **"Online `BackupDatabase` + WAL checkpoint + `IDbContextFactory` + remove `Cache=Shared`"**, because it guarantees transactionally complete pre-migration backups and short-lived, thread-safe `DbContext` instances for background services.

### Positive Consequences
- 100% consistent pre-migration snapshots in `%LocalAppData%/Lexora/backups/`.
- Clean separation between UI ViewModel reads (`AsNoTracking`) and background writes.

### Negative Consequences / Trade-offs
- Background services must explicitly dispose `await using var db = await _dbFactory.CreateDbContextAsync(ct)`.

## Compliance & Verification
- Integration tests in `Lexora.Tests.Integration` simulating v1.9.0 (`user_version = 2`) $\rightarrow$ v2.0 (`user_version = 3`) upgrades.
