# 04 — Database Schema & Zero-Data-Loss Migration (v1.9.0 → v2.0)

> Inherits and extends [`database_schema.md`](database_schema.md).

---

## 1. SQLite Engine & WAL Configuration

- **Location**: `%LocalAppData%/Lexora/data/lexora.db`
- **Target v2.0 Connection String**: `Data Source={dbPath};Default Timeout=15;Foreign Keys=True;` *(removing `Cache=Shared` per Microsoft.Data.Sqlite WAL best practices)*.
- **Active PRAGMAs** (set in `SqliteDatabaseInitializer`):
  - `PRAGMA journal_mode = WAL;`
  - `PRAGMA synchronous = NORMAL;`
  - `PRAGMA foreign_keys = ON;`
  - `PRAGMA busy_timeout = 15000;`
  - `PRAGMA cache_size = -8000;`
  - `PRAGMA temp_store = MEMORY;`
  - `PRAGMA mmap_size = 30000000;`

---

## 2. Existing Schema Baseline (22 `DbSet` Tables in v1.9.0)

`Words`, `WordMeanings`, `ExampleSentences`, `Topics`, `WordTopics`, `ExamTags`, `WordExamTags`, `ReviewCards`, `StudySessions`, `StudyLogs`, `GrammarRules`, `GrammarExamples`, `UserStreaks`, `LearningStorageItems`, `HomophoneGroups`, `HomophoneItems`, `StudyRoadmaps`, `RoadmapMilestones`, `RoadmapNodes`, `ConversationPhrases`, `MemoryTips`, `ItemCalibrations`.

---

## 3. v2.0 Schema Extensions (`VersionedSqliteMigrator` v3)

`VersionedSqliteMigrator` (`PRAGMA user_version`) will advance from `CurrentSchemaVersion = 2` to **`3`** with **100% additive, idempotent DDL**:

1. **New Table: `LearningSignals` (Closed-Loop Error & At-Risk Tracking)**:
   - `Id` (`INTEGER PRIMARY KEY AUTOINCREMENT`)
   - `SourceModule` (`TEXT NOT NULL` — `Quiz | CAT | ListeningLab | Grammar | ExamSim`)
   - `TargetEntityType` (`TEXT NOT NULL` — `Word | GrammarRule | ConversationPhrase`)
   - `TargetEntityId` (`INTEGER NOT NULL`)
   - `Severity` (`INTEGER NOT NULL DEFAULT 1` — 1: Minor, 2: Moderate, 3: Critical)
   - `DetailJson` (`TEXT NULL` — e.g. Dictation diff accuracy or confused option)
   - `IsResolved` (`INTEGER NOT NULL DEFAULT 0`)
   - `CreatedAtUtc` (`TEXT NOT NULL`)
   - Indexes: `IX_LearningSignals_Target (TargetEntityType, TargetEntityId, IsResolved)`, `IX_LearningSignals_CreatedAtUtc`.
2. **Additive Columns on `ReviewCards`**:
   - `Stability` (`REAL NOT NULL DEFAULT 0.0`) — FSRS v5 stability $S$
   - `Difficulty` (`REAL NOT NULL DEFAULT 5.0`) — FSRS v5 difficulty $D \in [1, 10]$
   - `Lapses` (`INTEGER NOT NULL DEFAULT 0`)
   - `IsAtRisk` (`INTEGER NOT NULL DEFAULT 0`)
   - `ConsecutiveCleanRecalls` (`INTEGER NOT NULL DEFAULT 0`)

---

## 4. Zero-Data-Loss Migration Protocol (v1.9.0 → v2.0)

> [!CAUTION]
> In v1.9.0, `VersionedSqliteMigrator.TryCreatePreMigrationBackup` used `File.Copy(dataSource, backupPath)`, which can miss uncheckpointed frames in `lexora.db-wal`.

**Mandatory v2.0 Pre-Migration Sequence:**
1. **Flush & Checkpoint**: Execute `PRAGMA wal_checkpoint(TRUNCATE);` on the open connection so all `-wal` frames are merged into `lexora.db`.
2. **Online Backup API**: Use `SqliteConnection.BackupDatabase(backupConnection)` to write an atomic, transactionally consistent snapshot to `%LocalAppData%/Lexora/backups/pre-v3-migration-{timestamp}.db`.
3. **Verify Magic Header & Integrity**: Run `PRAGMA quick_check;` on the backup before proceeding.
4. **Idempotent Transaction**: Execute v3 `CREATE TABLE IF NOT EXISTS` and column-checked `ALTER TABLE` statements inside a single SQLite transaction, then set `PRAGMA user_version = 3;`.
5. **Pre-Update Installer Snapshot**: `LexoraSetup.iss` (Inno Setup 6) copies `%LocalAppData%/Lexora/data/lexora.db` (if present and app is closed) to `%LocalAppData%/Lexora/backups/pre-update-v2.0.db` before installing binaries.
