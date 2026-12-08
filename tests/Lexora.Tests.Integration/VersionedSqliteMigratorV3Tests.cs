using FluentAssertions;
using Lexora.Infrastructure.Data;
using Lexora.Infrastructure.Data.Migrations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lexora.Tests.Integration;

public class VersionedSqliteMigratorV3Tests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;
    private readonly string _backupDir;

    public VersionedSqliteMigratorV3Tests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"lexora-v3-test-{Guid.NewGuid():N}");
        _backupDir = Path.Combine(_tempDir, "backups");
        Directory.CreateDirectory(_tempDir);
        Directory.CreateDirectory(_backupDir);
        _dbPath = Path.Combine(_tempDir, "lexora.db");
    }

    private DbContextOptions<LexoraDbContext> CreateOptions()
        => new DbContextOptionsBuilder<LexoraDbContext>()
            .UseSqlite($"Data Source={_dbPath};Default Timeout=15;Foreign Keys=True;")
            .AddInterceptors(new SqlitePragmaConnectionInterceptor())
            .Options;

    [Fact]
    public async Task PragmaInterceptor_ShouldEnforceWalForeignKeysAndBusyTimeout()
    {
        await using var ctx = new LexoraDbContext(CreateOptions());
        await ctx.Database.EnsureCreatedAsync();

        var conn = ctx.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
        {
            await ctx.Database.OpenConnectionAsync();
        }

        await using var journalCmd = conn.CreateCommand();
        journalCmd.CommandText = "PRAGMA journal_mode;";
        var journalMode = (await journalCmd.ExecuteScalarAsync())?.ToString();
        journalMode.Should().BeEquivalentTo("wal");

        await using var fkCmd = conn.CreateCommand();
        fkCmd.CommandText = "PRAGMA foreign_keys;";
        Convert.ToInt32(await fkCmd.ExecuteScalarAsync()).Should().Be(1);

        await using var timeoutCmd = conn.CreateCommand();
        timeoutCmd.CommandText = "PRAGMA busy_timeout;";
        Convert.ToInt32(await timeoutCmd.ExecuteScalarAsync()).Should().BeGreaterThanOrEqualTo(5000);
    }

    [Fact]
    public async Task MigrateToV3_FromV2Database_ShouldCreateOnlineBackupAndAddV3Schema()
    {
        // Create a baseline DB and downgrade PRAGMA user_version to 2 without v3 columns/table
        await using (var setupConn = new SqliteConnection($"Data Source={_dbPath};"))
        {
            await setupConn.OpenAsync();
            await using var cmd = setupConn.CreateCommand();
            cmd.CommandText = """
                PRAGMA journal_mode = WAL;
                CREATE TABLE "ReviewCards" (
                    "Id" TEXT NOT NULL PRIMARY KEY,
                    "WordId" TEXT NOT NULL,
                    "Status" INTEGER NOT NULL DEFAULT 0,
                    "EaseFactor" REAL NOT NULL DEFAULT 2.5,
                    "Stability" REAL NOT NULL DEFAULT 0.0,
                    "Difficulty" REAL NOT NULL DEFAULT 5.0,
                    "IntervalDays" INTEGER NOT NULL DEFAULT 0,
                    "Repetitions" INTEGER NOT NULL DEFAULT 0,
                    "Lapses" INTEGER NOT NULL DEFAULT 0,
                    "NextReviewAt" TEXT NOT NULL,
                    "TotalReviews" INTEGER NOT NULL DEFAULT 0,
                    "CorrectReviews" INTEGER NOT NULL DEFAULT 0,
                    "DesiredRetention" REAL NULL,
                    "IsLeech" INTEGER NOT NULL DEFAULT 0,
                    "LastElapsedDays" REAL NOT NULL DEFAULT 0.0,
                    "AverageResponseTimeMs" INTEGER NOT NULL DEFAULT 0,
                    "CreatedAt" TEXT NOT NULL,
                    "UpdatedAt" TEXT NULL
                );
                INSERT INTO "ReviewCards" ("Id", "WordId", "NextReviewAt", "CreatedAt")
                VALUES ('11111111-1111-1111-1111-111111111111', '22222222-2222-2222-2222-222222222222', '2026-12-08T00:00:00Z', '2026-12-08T00:00:00Z');
                PRAGMA user_version = 2;
                """;
            await cmd.ExecuteNonQueryAsync();
        }

        await using var ctx = new LexoraDbContext(CreateOptions());
        await VersionedSqliteMigrator.MigrateToLatestAsync(ctx, NullLogger.Instance, CancellationToken.None, _backupDir);

        // Verify pre-migration backup exists and passes quick_check
        var backups = Directory.GetFiles(_backupDir, "lexora.db.pre-migration-*.bak");
        backups.Should().HaveCount(1);

        await using (var backupConn = new SqliteConnection($"Data Source={backups[0]};Pooling=False;"))
        {
            await backupConn.OpenAsync();
            await using var checkCmd = backupConn.CreateCommand();
            checkCmd.CommandText = "PRAGMA quick_check;";
            (await checkCmd.ExecuteScalarAsync())?.ToString().Should().Be("ok");
        }

        // Verify user_version == 3 and v3 schema exists without losing existing rows
        var conn = ctx.Database.GetDbConnection();
        await using var verCmd = conn.CreateCommand();
        verCmd.CommandText = "PRAGMA user_version;";
        Convert.ToInt32(await verCmd.ExecuteScalarAsync()).Should().Be(3);

        await using var countCardsCmd = conn.CreateCommand();
        countCardsCmd.CommandText = "SELECT COUNT(*) FROM \"ReviewCards\" WHERE \"IsAtRisk\" = 0 AND \"ConsecutiveCleanRecalls\" = 0;";
        Convert.ToInt32(await countCardsCmd.ExecuteScalarAsync()).Should().Be(1);

        await using var checkTableCmd = conn.CreateCommand();
        checkTableCmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='LearningSignals';";
        Convert.ToInt32(await checkTableCmd.ExecuteScalarAsync()).Should().Be(1);
    }

    [Fact]
    public async Task InitializeAsync_CalledTwiceConsecutively_ShouldBeIdempotent()
    {
        await using var ctx = new LexoraDbContext(CreateOptions());
        var initializer = new SqliteDatabaseInitializer(ctx, NullLogger<SqliteDatabaseInitializer>.Instance);

        await initializer.InitializeAsync();
        var wordsAfterFirst = await ctx.Words.CountAsync();
        var grammarAfterFirst = await ctx.GrammarRules.CountAsync();
        var phrasesAfterFirst = await ctx.ConversationPhrases.CountAsync();
        var tipsAfterFirst = await ctx.MemoryTips.CountAsync();

        // Second run must not duplicate or fail
        await initializer.InitializeAsync();
        (await ctx.Words.CountAsync()).Should().Be(wordsAfterFirst);
        (await ctx.GrammarRules.CountAsync()).Should().Be(grammarAfterFirst);
        (await ctx.ConversationPhrases.CountAsync()).Should().Be(phrasesAfterFirst);
        (await ctx.MemoryTips.CountAsync()).Should().Be(tipsAfterFirst);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }
    }
}
