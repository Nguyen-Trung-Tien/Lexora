using FluentAssertions;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;
using Lexora.Infrastructure.Data;
using Lexora.Infrastructure.Data.Migrations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lexora.Tests.Integration;

public class LexoraV19ToV20UpgradeMigrationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;
    private readonly string _backupDir;

    public LexoraV19ToV20UpgradeMigrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"lexora-v19-v20-{Guid.NewGuid():N}");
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
    public async Task UpgradeFromV19_WithExistingUserData_ShouldCreatePreMigrationBackupAndPreserve100PercentData()
    {
        var wordId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        var grammarId = Guid.NewGuid();
        var streakId = Guid.NewGuid();

        // 1. Seed a realistic database and downgrade its schema to v1.9.0 (user_version = 1)
        await using (var seedCtx = new LexoraDbContext(CreateOptions()))
        {
            await seedCtx.Database.EnsureCreatedAsync();

            var word = new Word
            {
                Id = wordId,
                Term = "resilience",
                PhoneticUk = "/rɪˈzɪl.i.əns/",
                PhoneticUs = "/rɪˈzɪl.jəns/",
                Level = CefrLevel.C1,
                Meanings = new List<WordMeaning>
                {
                    new()
                    {
                        WordId = wordId,
                        PartOfSpeech = PartOfSpeech.Noun,
                        DefinitionEn = "The capacity to recover quickly from difficulties.",
                        DefinitionVi = "Khả năng phục hồi nhanh chóng sau khó khăn."
                    }
                }
            };
            seedCtx.Words.Add(word);

            var card = new ReviewCard
            {
                Id = cardId,
                WordId = wordId,
                Status = LearningStatus.Mastered,
                EaseFactor = 2.65,
                Stability = 18.4,
                Difficulty = 4.2,
                IntervalDays = 14,
                Repetitions = 5,
                Lapses = 1,
                TotalReviews = 6,
                CorrectReviews = 5,
                NextReviewAt = DateTime.UtcNow.AddDays(14)
            };
            seedCtx.ReviewCards.Add(card);

            seedCtx.StudyLogs.Add(new StudyLog
            {
                ReviewCardId = cardId,
                Rating = ReviewRating.Easy,
                ResponseTimeMs = 1400,
                ResultingStatus = LearningStatus.Mastered,
                ResultingIntervalDays = 14
            });

            seedCtx.UserStreaks.Add(new UserStreak
            {
                Id = streakId,
                CurrentStreak = 12,
                LongestStreak = 21,
                LastActiveDate = DateOnly.FromDateTime(DateTime.UtcNow),
                TotalDaysLearned = 30
            });

            seedCtx.GrammarRules.Add(new GrammarRule
            {
                Id = grammarId,
                Title = "Inversion with Negative Adverbials",
                Structure = "Never + Auxiliary + Subject + Main Verb",
                ExplanationEn = "Used for emphasis in formal English.",
                ExplanationVi = "Dùng để nhấn mạnh trong văn phong trang trọng.",
                Level = CefrLevel.C1,
                ExamTarget = ExamType.Ielts,
                Topic = "Inversion"
            });

            await seedCtx.SaveChangesAsync();
        }

        // Downgrade schema to v1.9.0 (user_version = 1, without v2/v3 columns & tables)
        SqliteConnection.ClearAllPools();
        await using (var rawConn = new SqliteConnection($"Data Source={_dbPath};"))
        {
            await rawConn.OpenAsync();
            await using var cmd = rawConn.CreateCommand();
            cmd.CommandText = """
                DROP TABLE IF EXISTS "LearningSignals";
                DROP TABLE IF EXISTS "ItemCalibrations";
                DROP INDEX IF EXISTS "IX_ReviewCards_IsLeech";
                DROP INDEX IF EXISTS "IX_ReviewCards_IsAtRisk_NextReviewAt";
                ALTER TABLE "ReviewCards" DROP COLUMN "DesiredRetention";
                ALTER TABLE "ReviewCards" DROP COLUMN "IsLeech";
                ALTER TABLE "ReviewCards" DROP COLUMN "LastElapsedDays";
                ALTER TABLE "ReviewCards" DROP COLUMN "AverageResponseTimeMs";
                ALTER TABLE "ReviewCards" DROP COLUMN "IsAtRisk";
                ALTER TABLE "ReviewCards" DROP COLUMN "ConsecutiveCleanRecalls";
                PRAGMA user_version = 1;
                """;
            await cmd.ExecuteNonQueryAsync();
        }

        // 2. Run real Pre-Migration Auto-Backup + VersionedSqliteMigrator upgrade to v2.0 (schema v3)
        SqliteConnection.ClearAllPools();
        await using (var upgradeCtx = new LexoraDbContext(CreateOptions()))
        {
            await VersionedSqliteMigrator.MigrateToLatestAsync(
                upgradeCtx,
                NullLogger.Instance,
                CancellationToken.None,
                _backupDir);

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

            // Verify schema upgraded to v3
            var conn = upgradeCtx.Database.GetDbConnection();
            await using (var verCmd = conn.CreateCommand())
            {
                verCmd.CommandText = "PRAGMA user_version;";
                Convert.ToInt32(await verCmd.ExecuteScalarAsync()).Should().Be(VersionedSqliteMigrator.CurrentSchemaVersion);
            }

            // 3. Assert 100% of Vocabulary, FSRS/SM-2 ReviewCards, StudyLogs, Streak, and Grammar preserved
            var migratedWord = await upgradeCtx.Words.Include(w => w.Meanings).SingleAsync(w => w.Id == wordId);
            migratedWord.Term.Should().Be("resilience");
            migratedWord.Meanings.Should().ContainSingle(m => m.DefinitionEn != null && m.DefinitionEn.Contains("recover quickly"));

            var migratedCard = await upgradeCtx.ReviewCards.SingleAsync(c => c.Id == cardId);
            migratedCard.Status.Should().Be(LearningStatus.Mastered);
            migratedCard.EaseFactor.Should().BeApproximately(2.65, 0.001);
            migratedCard.Stability.Should().BeApproximately(18.4, 0.001);
            migratedCard.Difficulty.Should().BeApproximately(4.2, 0.001);
            migratedCard.IntervalDays.Should().Be(14);
            migratedCard.Repetitions.Should().Be(5);

            var migratedLogs = await upgradeCtx.StudyLogs.Where(l => l.ReviewCardId == cardId).ToListAsync();
            migratedLogs.Should().ContainSingle(l => l.Rating == ReviewRating.Easy && l.ResultingIntervalDays == 14);

            var migratedStreak = await upgradeCtx.UserStreaks.SingleAsync(s => s.Id == streakId);
            migratedStreak.CurrentStreak.Should().Be(12);
            migratedStreak.LongestStreak.Should().Be(21);
            migratedStreak.TotalDaysLearned.Should().Be(30);

            var migratedGrammar = await upgradeCtx.GrammarRules.SingleAsync(g => g.Id == grammarId);
            migratedGrammar.Title.Should().Be("Inversion with Negative Adverbials");
            migratedGrammar.Level.Should().Be(CefrLevel.C1);
        }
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
