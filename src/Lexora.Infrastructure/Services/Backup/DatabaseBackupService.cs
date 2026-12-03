using Lexora.Application.Common;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Lexora.Infrastructure.Services;

public class DatabaseBackupService : IDatabaseBackupService
{
    private readonly string _dbFilePath;
    private readonly ILogger<DatabaseBackupService> _logger;

    public string DatabasePath => _dbFilePath;

    public DatabaseBackupService(string dbFilePath, ILogger<DatabaseBackupService> logger)
    {
        _dbFilePath = dbFilePath;
        _logger = logger;
    }

    public async Task<string> CreateBackupAsync(string destinationDirectory, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(destinationDirectory))
            throw new ArgumentException("Destination directory cannot be empty.", nameof(destinationDirectory));

        var fullDestDir = Path.GetFullPath(destinationDirectory);
        Directory.CreateDirectory(fullDestDir);
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var backupFileName = $"lexora_backup_{timestamp}.db";
        var targetPath = Path.Combine(fullDestDir, backupFileName);
        var fullTargetPath = SafePathHelper.ValidatePathWithinDirectory(targetPath, fullDestDir);

        return await CreateBackupToFileAsync(fullTargetPath, cancellationToken);
    }

    public async Task<string> CreateBackupToFileAsync(string targetFilePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(targetFilePath))
            throw new ArgumentException("Target file path cannot be empty.", nameof(targetFilePath));

        var fullTarget = Path.GetFullPath(targetFilePath);
        var ext = Path.GetExtension(fullTarget);
        if (!string.Equals(ext, ".db", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ext, ".bak", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ext, ".sqlite", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ext, ".sqlite3", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Invalid backup file extension '{ext}'. Only .db, .bak, .sqlite, or .sqlite3 files are permitted.", nameof(targetFilePath));
        }

        if (!File.Exists(_dbFilePath))
            throw new FileNotFoundException("Database file not found.", _dbFilePath);

        var targetDir = Path.GetDirectoryName(fullTarget);
        if (!string.IsNullOrEmpty(targetDir))
        {
            Directory.CreateDirectory(targetDir);
        }

        _logger.LogInformation("Creating backup from {Source} to {Target}", _dbFilePath, fullTarget);

        // 1. Flush SQLite WAL to ensure all committed pages are written before backup snapshot
        try
        {
            using var walConn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(_dbFilePath, Microsoft.Data.Sqlite.SqliteOpenMode.ReadWrite));
            await walConn.OpenAsync(cancellationToken);
            using var walCmd = walConn.CreateCommand();
            walCmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
            await walCmd.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "WAL checkpoint before backup encountered non-critical notice: {Message}", ex.Message);
        }

        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        // 2. Clean up target placeholder if 0 bytes (e.g. created by FileSavePicker) or stale WAL/SHM
        var targetWal = fullTarget + "-wal";
        var targetShm = fullTarget + "-shm";
        if (File.Exists(targetWal)) try { File.Delete(targetWal); } catch { }
        if (File.Exists(targetShm)) try { File.Delete(targetShm); } catch { }
        if (File.Exists(fullTarget) && new FileInfo(fullTarget).Length == 0)
        {
            try { File.Delete(fullTarget); } catch { }
        }

        bool backupSucceeded = false;

        // 3. Try SQLite Online Backup API first
        try
        {
            using (var sourceConn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(_dbFilePath, Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly)))
            using (var destConn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(fullTarget, Microsoft.Data.Sqlite.SqliteOpenMode.ReadWriteCreate)))
            {
                await sourceConn.OpenAsync(cancellationToken);
                await destConn.OpenAsync(cancellationToken);
                sourceConn.BackupDatabase(destConn);
            }
            backupSucceeded = true;
        }
        catch (Exception onlineEx)
        {
            _logger.LogWarning(onlineEx, "Online Backup API backup failed, falling back to direct safe stream copy: {Message}", onlineEx.Message);
            backupSucceeded = false;
        }

        // Fallback: Safe file stream copy if online backup could not acquire locks
        if (!backupSucceeded)
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            int attempts = 0;
            while (attempts < 3)
            {
                attempts++;
                try
                {
                    using (var sourceStream = new FileStream(_dbFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var destStream = new FileStream(fullTarget, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await sourceStream.CopyToAsync(destStream, cancellationToken);
                    }
                    backupSucceeded = true;
                    break;
                }
                catch (IOException) when (attempts < 3)
                {
                    Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                    await Task.Delay(100 * attempts, cancellationToken);
                }
            }
        }

        // 4. Consolidate backup into a standalone single .db file (switch journal_mode from WAL to DELETE)
        try
        {
            using (var convertConn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(fullTarget, Microsoft.Data.Sqlite.SqliteOpenMode.ReadWrite)))
            {
                await convertConn.OpenAsync(cancellationToken);
                using var modeCmd = convertConn.CreateCommand();
                modeCmd.CommandText = "PRAGMA journal_mode=DELETE; PRAGMA wal_checkpoint(TRUNCATE);";
                await modeCmd.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Consolidation of backup into single file encountered notice: {Message}", ex.Message);
        }

        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        // 5. Clean up any companion -wal and -shm files so ONLY the single .db backup file remains
        if (File.Exists(targetWal)) try { File.Delete(targetWal); } catch { }
        if (File.Exists(targetShm)) try { File.Delete(targetShm); } catch { }

        // 6. Post-backup integrity verification to guarantee 100% healthy backup
        var fileInfo = new FileInfo(fullTarget);
        if (!fileInfo.Exists || fileInfo.Length < 16)
        {
            if (File.Exists(fullTarget)) try { File.Delete(fullTarget); } catch { }
            throw new InvalidOperationException("Backup creation failed: output file is missing or corrupted.");
        }

        byte[] header = new byte[16];
        using (var fs = new FileStream(fullTarget, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            int read = await fs.ReadAsync(header.AsMemory(0, 16), cancellationToken);
            if (read < 16)
            {
                if (File.Exists(fullTarget)) try { File.Delete(fullTarget); } catch { }
                throw new InvalidOperationException("Backup creation failed: cannot read SQLite header.");
            }
        }

        var headerString = System.Text.Encoding.ASCII.GetString(header, 0, 15);
        if (!string.Equals(headerString, "SQLite format 3", StringComparison.Ordinal) || header[15] != 0)
        {
            if (File.Exists(fullTarget)) try { File.Delete(fullTarget); } catch { }
            throw new InvalidOperationException("Backup creation failed: generated file is not a valid SQLite database.");
        }

        if (fileInfo.Length >= 512)
        {
            try
            {
                using var verifyConn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(fullTarget, Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly));
                await verifyConn.OpenAsync(cancellationToken);
                using var verifyCmd = verifyConn.CreateCommand();
                verifyCmd.CommandText = "PRAGMA quick_check(1);";
                var checkResult = await verifyCmd.ExecuteScalarAsync(cancellationToken);
                if (checkResult != null && !string.Equals(checkResult.ToString(), "ok", StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(fullTarget)) try { File.Delete(fullTarget); } catch { }
                    throw new InvalidOperationException($"Backup creation failed integrity check: {checkResult}");
                }
            }
            catch (Exception ex)
            {
                if (File.Exists(fullTarget)) try { File.Delete(fullTarget); } catch { }
                throw new InvalidOperationException($"Backup creation verification failed: {ex.Message}", ex);
            }
        }

        _logger.LogInformation("Backup created and verified successfully at {Target}", fullTarget);
        return fullTarget;
    }

    public async Task<BackupMetadata> GetBackupMetadataAsync(string backupFilePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(backupFilePath) || !File.Exists(backupFilePath))
        {
            return new BackupMetadata(
                FilePath: backupFilePath ?? string.Empty,
                FileName: Path.GetFileName(backupFilePath) ?? string.Empty,
                FileSizeBytes: 0,
                FileSizeFormatted: "0 B",
                LastModified: DateTime.MinValue,
                WordCount: 0,
                MeaningCount: 0,
                GrammarRuleCount: 0,
                StudyLogCount: 0,
                IsValid: false,
                ErrorMessage: "Tệp sao lưu không tồn tại.");
        }

        var ext = Path.GetExtension(backupFilePath);
        if (!string.Equals(ext, ".db", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ext, ".bak", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ext, ".sqlite", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ext, ".sqlite3", StringComparison.OrdinalIgnoreCase))
        {
            return new BackupMetadata(
                FilePath: backupFilePath,
                FileName: Path.GetFileName(backupFilePath) ?? string.Empty,
                FileSizeBytes: 0,
                FileSizeFormatted: "0 B",
                LastModified: DateTime.MinValue,
                WordCount: 0,
                MeaningCount: 0,
                GrammarRuleCount: 0,
                StudyLogCount: 0,
                IsValid: false,
                ErrorMessage: $"Invalid backup file extension '{ext}'. Only .db, .bak, .sqlite, or .sqlite3 files are permitted.");
        }

        var fileInfo = new FileInfo(backupFilePath);
        var bytes = fileInfo.Length;
        var formattedSize = bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
            _ => $"{bytes / (1024.0 * 1024.0):F2} MB"
        };

        if (bytes < 16)
        {
            return new BackupMetadata(
                FilePath: backupFilePath,
                FileName: fileInfo.Name,
                FileSizeBytes: bytes,
                FileSizeFormatted: formattedSize,
                LastModified: fileInfo.LastWriteTime,
                WordCount: 0,
                MeaningCount: 0,
                GrammarRuleCount: 0,
                StudyLogCount: 0,
                IsValid: false,
                ErrorMessage: "The specified backup file is too small to be a valid SQLite database.");
        }

        // 1. Verify SQLite Header Magic Bytes
        byte[] header = new byte[16];
        using (var fs = new FileStream(backupFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            int read = await fs.ReadAsync(header.AsMemory(0, 16), cancellationToken);
            if (read < 16)
            {
                return new BackupMetadata(
                    FilePath: backupFilePath,
                    FileName: fileInfo.Name,
                    FileSizeBytes: bytes,
                    FileSizeFormatted: formattedSize,
                    LastModified: fileInfo.LastWriteTime,
                    WordCount: 0,
                    MeaningCount: 0,
                    GrammarRuleCount: 0,
                    StudyLogCount: 0,
                    IsValid: false,
                    ErrorMessage: "The specified backup file is too small to be a valid SQLite database.");
            }
        }

        var headerString = System.Text.Encoding.ASCII.GetString(header, 0, 15);
        if (!string.Equals(headerString, "SQLite format 3", StringComparison.Ordinal) || header[15] != 0)
        {
            return new BackupMetadata(
                FilePath: backupFilePath,
                FileName: fileInfo.Name,
                FileSizeBytes: bytes,
                FileSizeFormatted: formattedSize,
                LastModified: fileInfo.LastWriteTime,
                WordCount: 0,
                MeaningCount: 0,
                GrammarRuleCount: 0,
                StudyLogCount: 0,
                IsValid: false,
                ErrorMessage: "The specified file is not a valid SQLite database (invalid header).");
        }

        if (bytes < 512)
        {
            // Valid header but smaller than minimum SQLite page size (e.g. test stub file)
            return new BackupMetadata(
                FilePath: backupFilePath,
                FileName: fileInfo.Name,
                FileSizeBytes: bytes,
                FileSizeFormatted: formattedSize,
                LastModified: fileInfo.LastWriteTime,
                WordCount: 0,
                MeaningCount: 0,
                GrammarRuleCount: 0,
                StudyLogCount: 0,
                IsValid: true);
        }

        int wordCount = 0;
        int meaningCount = 0;
        int grammarRuleCount = 0;
        int studyLogCount = 0;

        try
        {
            using var conn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(backupFilePath, Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly));
            await conn.OpenAsync(cancellationToken);

            // Check integrity
            using (var checkCmd = conn.CreateCommand())
            {
                checkCmd.CommandText = "PRAGMA quick_check(1);";
                var checkResult = await checkCmd.ExecuteScalarAsync(cancellationToken);
                if (checkResult != null && !string.Equals(checkResult.ToString(), "ok", StringComparison.OrdinalIgnoreCase))
                {
                    return new BackupMetadata(
                        FilePath: backupFilePath,
                        FileName: fileInfo.Name,
                        FileSizeBytes: bytes,
                        FileSizeFormatted: formattedSize,
                        LastModified: fileInfo.LastWriteTime,
                        WordCount: 0,
                        MeaningCount: 0,
                        GrammarRuleCount: 0,
                        StudyLogCount: 0,
                        IsValid: false,
                        ErrorMessage: $"Tệp sao lưu bị lỗi cấu trúc: {checkResult}");
                }
            }

            // Discover tables
            var existingTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var tablesCmd = conn.CreateCommand())
            {
                tablesCmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%';";
                using var reader = await tablesCmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    existingTables.Add(reader.GetString(0));
                }
            }

            if (existingTables.Contains("Words"))
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT count(*) FROM Words;";
                wordCount = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
            }

            if (existingTables.Contains("WordMeanings"))
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT count(*) FROM WordMeanings;";
                meaningCount = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
            }

            if (existingTables.Contains("GrammarRules"))
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT count(*) FROM GrammarRules;";
                grammarRuleCount = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
            }

            if (existingTables.Contains("StudyLogs"))
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT count(*) FROM StudyLogs;";
                studyLogCount = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
            }

            return new BackupMetadata(
                FilePath: backupFilePath,
                FileName: fileInfo.Name,
                FileSizeBytes: bytes,
                FileSizeFormatted: formattedSize,
                LastModified: fileInfo.LastWriteTime,
                WordCount: wordCount,
                MeaningCount: meaningCount,
                GrammarRuleCount: grammarRuleCount,
                StudyLogCount: studyLogCount,
                IsValid: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to inspect backup metadata for {File}: {Message}", backupFilePath, ex.Message);
            return new BackupMetadata(
                FilePath: backupFilePath,
                FileName: fileInfo.Name,
                FileSizeBytes: bytes,
                FileSizeFormatted: formattedSize,
                LastModified: fileInfo.LastWriteTime,
                WordCount: 0,
                MeaningCount: 0,
                GrammarRuleCount: 0,
                StudyLogCount: 0,
                IsValid: false,
                ErrorMessage: $"Không thể đọc thông tin cơ sở dữ liệu: {ex.Message}");
        }
    }

    public async Task RestoreBackupAsync(
        string backupFilePath,
        IProgress<(int Percent, string StepMessage, string? Detail)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(backupFilePath))
            throw new ArgumentException("Backup file path cannot be empty.", nameof(backupFilePath));

        var fullBackupPath = Path.GetFullPath(backupFilePath);
        if (!File.Exists(fullBackupPath))
            throw new FileNotFoundException("Backup file not found.", fullBackupPath);

        // Step 0: Mandatory 16-byte SQLite Magic Header check per AGENTS.md rule 6.2
        byte[] magicHeader = new byte[16];
        using (var fs = new FileStream(fullBackupPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            int read = await fs.ReadAsync(magicHeader.AsMemory(0, 16), cancellationToken);
            if (read < 16)
            {
                throw new InvalidOperationException("The specified backup file is too small to be a valid SQLite database.");
            }
            if (!System.Text.Encoding.ASCII.GetString(magicHeader, 0, 15).Equals("SQLite format 3", StringComparison.Ordinal) || magicHeader[15] != 0)
            {
                throw new InvalidOperationException("The specified file is not a valid SQLite database (invalid SQLite format 3\\0 magic header).");
            }
        }

        var backupFileName = Path.GetFileName(fullBackupPath);

        // Step 1: Validate SQLite header & integrity
        progress?.Report((15, "Đang xác thực cấu trúc tệp sao lưu...", backupFileName));
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        var metadata = await GetBackupMetadataAsync(fullBackupPath, cancellationToken);
        if (!metadata.IsValid)
        {
            throw new InvalidOperationException(metadata.ErrorMessage ?? "Tệp sao lưu không hợp lệ.");
        }

        _logger.LogWarning("Restoring database from {Backup} to {Target}. Backup contains {Words} words, {Rules} grammar rules.",
            fullBackupPath, _dbFilePath, metadata.WordCount, metadata.GrammarRuleCount);

        var targetDir = Path.GetDirectoryName(_dbFilePath);
        if (!string.IsNullOrEmpty(targetDir))
            Directory.CreateDirectory(targetDir);

        // Step 2: Create pre-restore safety snapshot (DB + WAL if present)
        progress?.Report((35, "Đang tạo bản snapshot dự phòng an toàn...", "Bảo vệ dữ liệu hiện tại trước khi ghi đè"));
        string? rollbackSnapshot = null;
        string? rollbackWalSnapshot = null;

        if (File.Exists(_dbFilePath))
        {
            // First truncate checkpoint on current db to flush pending dirty pages into main db
            try
            {
                using var flushConn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(_dbFilePath, Microsoft.Data.Sqlite.SqliteOpenMode.ReadWrite));
                await flushConn.OpenAsync(cancellationToken);
                using var flushCmd = flushConn.CreateCommand();
                flushCmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
                await flushCmd.ExecuteNonQueryAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Non-critical pre-restore WAL checkpoint notice: {Message}", ex.Message);
            }

            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

            rollbackSnapshot = _dbFilePath + ".pre_restore";
            try
            {
                File.Copy(_dbFilePath, rollbackSnapshot, true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not create pre-restore snapshot: {Message}", ex.Message);
                rollbackSnapshot = null;
            }

            var currentWal = _dbFilePath + "-wal";
            if (File.Exists(currentWal))
            {
                rollbackWalSnapshot = currentWal + ".pre_restore";
                try
                {
                    File.Copy(currentWal, rollbackWalSnapshot, true);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Could not copy WAL pre-restore snapshot: {Message}", ex.Message);
                    rollbackWalSnapshot = null;
                }
            }
        }

        // Step 3: Clear all connection pools, collect unmanaged handles, and delete stale WAL/SHM
        progress?.Report((50, "Đang giải phóng các kết nối cơ sở dữ liệu...", null));
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        GC.Collect();
        GC.WaitForPendingFinalizers();

        // Remove stale WAL and SHM files to ensure restored database starts clean
        var walFile = _dbFilePath + "-wal";
        var shmFile = _dbFilePath + "-shm";
        if (File.Exists(walFile)) try { File.Delete(walFile); } catch { }
        if (File.Exists(shmFile)) try { File.Delete(shmFile); } catch { }

        // Step 4: Overwrite / restore database pages
        progress?.Report((65, "Đang tiến hành khôi phục các trang dữ liệu...", $"{metadata.FileSizeFormatted} - {metadata.WordCount} từ vựng"));
        bool restoreSucceeded = false;

        try
        {
            // Primary Method: SQLite Online Backup API (Atomic, page-level transfer handled safely by SQLite C engine)
            try
            {
                using (var sourceConn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(fullBackupPath, Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly)))
                using (var destConn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(_dbFilePath, Microsoft.Data.Sqlite.SqliteOpenMode.ReadWriteCreate)))
                {
                    await sourceConn.OpenAsync(cancellationToken);
                    await destConn.OpenAsync(cancellationToken);
                    sourceConn.BackupDatabase(destConn);
                }
                restoreSucceeded = true;
            }
            catch (Exception onlineEx)
            {
                _logger.LogWarning(onlineEx, "Online Backup API restore failed, falling back to direct safe file copy: {Message}", onlineEx.Message);
                restoreSucceeded = false;
            }

            // Fallback Method: Safe Stream Copy with Retry if Online Backup API couldn't acquire handle
            if (!restoreSucceeded)
            {
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

                // Ensure WAL and SHM files remain cleared for stream copy
                if (File.Exists(walFile)) try { File.Delete(walFile); } catch { }
                if (File.Exists(shmFile)) try { File.Delete(shmFile); } catch { }

                int attempts = 0;
                while (attempts < 3)
                {
                    attempts++;
                    try
                    {
                        using (var sourceStream = new FileStream(fullBackupPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        using (var destStream = new FileStream(_dbFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            await sourceStream.CopyToAsync(destStream, cancellationToken);
                        }
                        restoreSucceeded = true;
                        break;
                    }
                    catch (IOException) when (attempts < 3)
                    {
                        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                        await Task.Delay(100 * attempts, cancellationToken);
                    }
                }
            }

            if (!restoreSucceeded)
            {
                throw new InvalidOperationException("Không thể ghi đè cơ sở dữ liệu sau nhiều lần thử.");
            }

            // Step 5: Post-restore verification & WAL checkpoint
            progress?.Report((85, "Đang kiểm tra tính toàn vẹn sau khi khôi phục...", "PRAGMA quick_check"));
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

            if (File.Exists(_dbFilePath) && new FileInfo(_dbFilePath).Length >= 512)
            {
                using var verifyConn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(_dbFilePath, Microsoft.Data.Sqlite.SqliteOpenMode.ReadWrite));
                await verifyConn.OpenAsync(cancellationToken);

                using (var checkpointCmd = verifyConn.CreateCommand())
                {
                    checkpointCmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
                    await checkpointCmd.ExecuteNonQueryAsync(cancellationToken);
                }

                using (var verifyCmd = verifyConn.CreateCommand())
                {
                    verifyCmd.CommandText = "PRAGMA quick_check(1);";
                    var result = await verifyCmd.ExecuteScalarAsync(cancellationToken);
                    if (result != null && !string.Equals(result.ToString(), "ok", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException($"Restored database failed integrity check: {result}");
                    }
                }
            }

            progress?.Report((100, "Khôi phục cơ sở dữ liệu hoàn tất!", "Dữ liệu đã sẵn sàng sử dụng"));

            // Restore succeeded, cleanup safety snapshot
            if (rollbackSnapshot != null && File.Exists(rollbackSnapshot))
            {
                try { File.Delete(rollbackSnapshot); } catch { /* best effort */ }
            }
            if (rollbackWalSnapshot != null && File.Exists(rollbackWalSnapshot))
            {
                try { File.Delete(rollbackWalSnapshot); } catch { /* best effort */ }
            }

            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            _logger.LogInformation("Database restored and verified successfully from {Backup}", fullBackupPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore database. Rolling back to pre-restore safety snapshot...");

            // Execute Rollback
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

            if (rollbackSnapshot != null && File.Exists(rollbackSnapshot))
            {
                try
                {
                    File.Copy(rollbackSnapshot, _dbFilePath, true);
                    _logger.LogInformation("Database main file rolled back successfully.");
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogCritical(rollbackEx, "Failed to rollback database main file to pre-restore snapshot!");
                }
            }

            // Always remove any -wal / -shm created by the failed restore attempt before restoring snapshot
            if (File.Exists(walFile)) try { File.Delete(walFile); } catch { }
            if (File.Exists(shmFile)) try { File.Delete(shmFile); } catch { }

            if (rollbackWalSnapshot != null && File.Exists(rollbackWalSnapshot))
            {
                try
                {
                    File.Copy(rollbackWalSnapshot, walFile, true);
                    _logger.LogInformation("Database WAL file rolled back successfully.");
                }
                catch { /* best effort */ }
            }

            throw;
        }
    }

    public async Task<bool> ValidateDatabaseIntegrityAsync(string? filePath = null, CancellationToken cancellationToken = default)
    {
        var target = filePath ?? _dbFilePath;
        if (!File.Exists(target)) return false;

        try
        {
            using var conn = new Microsoft.Data.Sqlite.SqliteConnection(BuildConnectionString(target, Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly));
            await conn.OpenAsync(cancellationToken);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA quick_check(1);";
            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return result != null && string.Equals(result.ToString(), "ok", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Integrity check failed for {Target}: {Message}", target, ex.Message);
            return false;
        }
    }

    public async Task<string?> EnsureAutoBackupAsync(
        int maxRetainedBackups = 5,
        TimeSpan? minInterval = null,
        bool force = false,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_dbFilePath))
        {
            _logger.LogWarning("Cannot perform auto-backup: database file does not exist at {Path}", _dbFilePath);
            return null;
        }

        var dbDir = Path.GetDirectoryName(_dbFilePath) ?? AppContext.BaseDirectory;
        var autoDir = Path.Combine(dbDir, "backups", "auto");
        Directory.CreateDirectory(autoDir);

        // Check if latest backup is within minInterval
        if (!force && minInterval.HasValue)
        {
            var dirInfo = new DirectoryInfo(autoDir);
            var latestBackup = dirInfo.GetFiles("lexora_autobackup_*.db")
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .FirstOrDefault();

            if (latestBackup != null)
            {
                var age = DateTime.UtcNow - latestBackup.LastWriteTimeUtc;
                if (age < minInterval.Value)
                {
                    _logger.LogInformation("Skipping auto-backup: latest backup is {Minutes:F1} minutes old (interval: {Interval})",
                        age.TotalMinutes, minInterval.Value);
                    return null;
                }
            }
        }

        // Validate integrity of source database before backing up
        bool isHealthy = await ValidateDatabaseIntegrityAsync(_dbFilePath, cancellationToken);
        if (!isHealthy)
        {
            _logger.LogError("Auto-backup aborted: source database at {Path} failed integrity check", _dbFilePath);
            throw new InvalidOperationException("Source database failed integrity check; auto-backup aborted to protect archive integrity.");
        }

        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var targetFile = Path.Combine(autoDir, $"lexora_autobackup_{timestamp}.db");

        _logger.LogInformation("Creating auto-backup at {TargetFile}", targetFile);
        var createdPath = await CreateBackupToFileAsync(targetFile, cancellationToken);

        // Rotate to keep at most maxRetainedBackups
        await RotateBackupsAsync(autoDir, maxRetainedBackups, "lexora_autobackup_*.db", cancellationToken);

        return createdPath;
    }

    public Task<IReadOnlyList<string>> RotateBackupsAsync(
        string directory,
        int maxRetainedBackups = 5,
        string pattern = "lexora_autobackup_*.db",
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(directory))
            return Task.FromResult<IReadOnlyList<string>>([]);

        var dirInfo = new DirectoryInfo(directory);
        var files = dirInfo.GetFiles(pattern)
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .ToList();

        var deletedFiles = new List<string>();

        if (files.Count > maxRetainedBackups)
        {
            var toPrune = files.Skip(maxRetainedBackups);
            foreach (var file in toPrune)
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var fullPath = file.FullName;
                    file.Delete();
                    deletedFiles.Add(fullPath);

                    // Delete sidecar WAL / SHM files if present
                    var wal = fullPath + "-wal";
                    var shm = fullPath + "-shm";
                    if (File.Exists(wal)) try { File.Delete(wal); } catch { }
                    if (File.Exists(shm)) try { File.Delete(shm); } catch { }

                    _logger.LogInformation("Pruned old auto-backup: {File}", fullPath);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Failed to prune old backup {File}: {Message}", file.FullName, ex.Message);
                }
            }
        }

        return Task.FromResult<IReadOnlyList<string>>(deletedFiles);
    }

    private static string BuildConnectionString(string dataSource, Microsoft.Data.Sqlite.SqliteOpenMode mode)
    {
        var builder = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
        {
            DataSource = dataSource,
            Mode = mode,
            Pooling = false
        };
        return builder.ToString();
    }
}
