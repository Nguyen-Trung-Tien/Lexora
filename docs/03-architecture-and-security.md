# 03 — Architecture, Concurrency & Security Specification

> Inherits and extends [`architecture.md`](architecture.md) and [`api_and_services.md`](api_and_services.md).

---

## 1. Clean Architecture & Layer Boundaries

- **`Lexora.Domain`**: Pure .NET 10. Zero external NuGet or project references.
- **`Lexora.Application`**: References only `Lexora.Domain` (+ `Microsoft.Extensions.DependencyInjection.Abstractions` & `Logging.Abstractions`).
- **`Lexora.Infrastructure`**: References `Lexora.Application` and `Lexora.Domain`. Implements EF Core 10, SQLite WAL, Audio Cache, Backups, and Updates.
- **`Lexora.Presentation`**: WinUI 3 client. References `Application`, `Infrastructure`, `Domain`. **NEVER** references `LexoraDbContext` directly.

---

## 2. Brownfield Architecture Critique & v2.0 Mitigations

Direct audit of the v1.9.0 codebase identified 5 structural risks to resolve in v2.0:

| Area | v1.9.0 Finding | v2.0 Target Fix |
| :--- | :--- | :--- |
| **Page Scope Lifecycle** | `App.ReleaseScopeForPage` uses reflection (`GetProperty("ViewModel")`), and `PhrasesPage.xaml` enables `NavigationCacheMode`, pinning its `IServiceScope` + `LexoraDbContext` indefinitely. | Introduce explicit `IScopedPage` interface; disable `NavigationCacheMode` on all Hub pages (use lightweight in-memory filter state instead); enforce `Unloaded` event unsubscription on all sub-views. |
| **DbContext Contention** | `AddIsolatedScopedViewModel<T>` holds a long-lived `LexoraDbContext` per ViewModel; `DependencyInjection.cs` uses `Cache=Shared`. | Remove `Cache=Shared` (use WAL + default pooling); use `IDbContextFactory<LexoraDbContext>` for short-lived background worker scopes (Audio Cache, FSRS analytics, Auto-Backup) and `AsNoTracking()` for read queries. |
| **UI Thread Safety** | `App.LogCrash` writes synchronously via `File.AppendAllText`; large unvirtualized lists risk layout stalls. | Queue crash/diagnostic writes asynchronously; enforce UI Virtualization for lists $> 50$ items; pass `CancellationToken` to every async command. |
| **Multi-DPI (100%–200%)** | `PerMonitorV2` is enabled, `MinWindowWidth = 960`, but fixed `320px/360px` panels clip at 150%–200% DPI. | Implement 3 `AdaptiveTrigger` breakpoints (`Compact < 900`, `Medium 900–1279`, `Expanded >= 1280` DIPs) and `XamlRoot.RasterizationScale`-aware canvas sizing. |
| **Package Governance** | Package versions are inline in `.csproj` files; `NuGetAudit` is not configured in `Directory.Build.props`. | Adopt Central Package Management (`Directory.Packages.props`) and enable `NuGetAudit` (`NuGetAuditMode=all`, `NuGetAuditLevel=moderate`, fail on `NU1902;NU1903;NU1904`). |

---

## 3. `Result<T, AppError>` & `ERROR_CODES` Contract (Additive)

To eliminate silent failures and raw exception leaks in UI flows while preserving the 647 existing tests:

```csharp
public sealed record AppError(
    string Code,           // e.g. "LEX_DB_LOCKED", "LEX_IMPORT_TOO_LARGE", "LEX_AUDIO_TTS_UNAVAILABLE"
    string LocalizationKey,// Maps to LocalizationService ("Err_DbLocked", etc.) in vi-VN <-> en-US
    string? Detail = null,
    bool IsRecoverable = true);
```

- **Standard Error Code Prefixes**:
  - `LEX_DB_*`: SQLite lock, migration, or backup integrity errors.
  - `LEX_IO_*`: Path traversal blocked (`SafePathHelper`), file not found, >20MB import ceiling.
  - `LEX_SRS_*`: Invalid rating or missing review card.
  - `LEX_AUDIO_*`: Cache miss, TTS voice unavailable (triggers `Partial/Degraded` UI state).
  - `LEX_NET_*`: GitHub Release update check offline/timeout.

---

## 4. Security & Data Protection Invariants

1. **Single-Instance Lock**: `Program.cs` uses `AppInstance.FindOrRegisterForKey("Lexora_Desktop_SingleInstance_Key")` with `AllowSetForegroundWindow` + `RedirectActivationToAsync`.
2. **Path Traversal Defense**: Every export, backup, and audio cache path MUST pass `SafePathHelper.EnsureSafePath(baseDir, filename)`.
3. **Import Ceiling**: CSV/JSON/TXT parsers enforce a strict `20 MB` ceiling and normalize/deduplicate records before batch insert.
4. **Magic Header Check**: Database restore validates the 16-byte `"SQLite format 3\0"` header and flushes `SqliteConnection.ClearAllPools()` before replacing `lexora.db`.
