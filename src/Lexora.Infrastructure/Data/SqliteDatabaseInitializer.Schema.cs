using Lexora.Domain.Entities;
using Lexora.Domain.Entities.Phrases;
using Lexora.Domain.Enums;
using Lexora.Infrastructure.Data.Migrations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Lexora.Infrastructure.Data;

public partial class SqliteDatabaseInitializer
{
    private async Task EnsureSchemaCompatibilityAsync(CancellationToken cancellationToken)
    {
        try
        {
            var connection = _context.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
            {
                await connection.OpenAsync(cancellationToken);
            }

            using var cmd = connection.CreateCommand();
            cmd.CommandText = "PRAGMA table_info(\"StudyLogs\");";
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            bool needsStudySessionIdMigration = false;
            while (await reader.ReadAsync(cancellationToken))
            {
                var colName = reader.GetString(1);
                var notNull = reader.GetInt32(3);
                if (string.Equals(colName, "StudySessionId", StringComparison.OrdinalIgnoreCase) && notNull == 1)
                {
                    needsStudySessionIdMigration = true;
                    break;
                }
            }
            reader.Close();

            if (needsStudySessionIdMigration)
            {
                _logger.LogInformation("Migrating StudyLogs table to allow NULL StudySessionId...");
                const string migrationSql = """
                    PRAGMA foreign_keys = OFF;
                    CREATE TABLE "StudyLogs_temp" (
                        "Id" TEXT NOT NULL CONSTRAINT "PK_StudyLogs" PRIMARY KEY,
                        "StudySessionId" TEXT NULL,
                        "ReviewCardId" TEXT NOT NULL,
                        "Rating" INTEGER NOT NULL,
                        "ResponseTimeMs" INTEGER NOT NULL,
                        "ResultingStatus" INTEGER NOT NULL,
                        "ResultingIntervalDays" INTEGER NOT NULL,
                        "CreatedAt" TEXT NOT NULL,
                        "UpdatedAt" TEXT NOT NULL,
                        CONSTRAINT "FK_StudyLogs_ReviewCards_ReviewCardId" FOREIGN KEY ("ReviewCardId") REFERENCES "ReviewCards" ("Id") ON DELETE CASCADE,
                        CONSTRAINT "FK_StudyLogs_StudySessions_StudySessionId" FOREIGN KEY ("StudySessionId") REFERENCES "StudySessions" ("Id") ON DELETE SET NULL
                    );
                    INSERT INTO "StudyLogs_temp" SELECT "Id", "StudySessionId", "ReviewCardId", "Rating", "ResponseTimeMs", "ResultingStatus", "ResultingIntervalDays", "CreatedAt", "UpdatedAt" FROM "StudyLogs";
                    DROP TABLE "StudyLogs";
                    ALTER TABLE "StudyLogs_temp" RENAME TO "StudyLogs";
                    CREATE INDEX IF NOT EXISTS "IX_StudyLogs_CreatedAt" ON "StudyLogs" ("CreatedAt");
                    CREATE INDEX IF NOT EXISTS "IX_StudyLogs_ReviewCardId" ON "StudyLogs" ("ReviewCardId");
                    CREATE INDEX IF NOT EXISTS "IX_StudyLogs_StudySessionId" ON "StudyLogs" ("StudySessionId");
                    PRAGMA foreign_keys = ON;
                    """;
                await _context.Database.ExecuteSqlRawAsync(migrationSql, cancellationToken);
                _logger.LogInformation("StudyLogs table successfully migrated.");
            }

            const string createStorageTableSql = """
                CREATE TABLE IF NOT EXISTS "LearningStorageItems" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_LearningStorageItems" PRIMARY KEY,
                    "ItemType" INTEGER NOT NULL,
                    "WordId" TEXT NULL,
                    "GrammarRuleId" TEXT NULL,
                    "Status" INTEGER NOT NULL,
                    "ReasonAdded" INTEGER NOT NULL,
                    "Note" TEXT NULL,
                    "IncorrectCount" INTEGER NOT NULL DEFAULT 0,
                    "CorrectCount" INTEGER NOT NULL DEFAULT 0,
                    "EaseFactor" REAL NOT NULL DEFAULT 2.5,
                    "IntervalDays" INTEGER NOT NULL DEFAULT 1,
                    "Repetitions" INTEGER NOT NULL DEFAULT 0,
                    "Lapses" INTEGER NOT NULL DEFAULT 0,
                    "RetentionProbability" REAL NOT NULL DEFAULT 50.0,
                    "LastReviewedAt" TEXT NULL,
                    "NextReviewAt" TEXT NOT NULL,
                    "CreatedAt" TEXT NOT NULL,
                    "UpdatedAt" TEXT NOT NULL,
                    CONSTRAINT "FK_LearningStorageItems_Words_WordId" FOREIGN KEY ("WordId") REFERENCES "Words" ("Id") ON DELETE CASCADE,
                    CONSTRAINT "FK_LearningStorageItems_GrammarRules_GrammarRuleId" FOREIGN KEY ("GrammarRuleId") REFERENCES "GrammarRules" ("Id") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_LearningStorageItems_ItemType" ON "LearningStorageItems" ("ItemType");
                CREATE INDEX IF NOT EXISTS "IX_LearningStorageItems_Status" ON "LearningStorageItems" ("Status");
                CREATE INDEX IF NOT EXISTS "IX_LearningStorageItems_NextReviewAt" ON "LearningStorageItems" ("NextReviewAt");
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_LearningStorageItems_WordId" ON "LearningStorageItems" ("WordId") WHERE "WordId" IS NOT NULL;
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_LearningStorageItems_GrammarRuleId" ON "LearningStorageItems" ("GrammarRuleId") WHERE "GrammarRuleId" IS NOT NULL;
                CREATE INDEX IF NOT EXISTS "IX_ReviewCards_Status_NextReviewAt" ON "ReviewCards" ("Status", "NextReviewAt");
                CREATE INDEX IF NOT EXISTS "IX_StudyLogs_ReviewCardId_CreatedAt" ON "StudyLogs" ("ReviewCardId", "CreatedAt");
                CREATE INDEX IF NOT EXISTS "IX_StudyLogs_StudySessionId_CreatedAt" ON "StudyLogs" ("StudySessionId", "CreatedAt");
                """;
            await _context.Database.ExecuteSqlRawAsync(createStorageTableSql, cancellationToken);

            const string createHomophonesTablesSql = """
                CREATE TABLE IF NOT EXISTS "HomophoneGroups" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_HomophoneGroups" PRIMARY KEY,
                    "Title" TEXT NOT NULL,
                    "PhoneticIpa" TEXT NOT NULL DEFAULT '',
                    "Type" INTEGER NOT NULL DEFAULT 0,
                    "DifficultyLevel" INTEGER NOT NULL DEFAULT 0,
                    "ExamTag" INTEGER NOT NULL DEFAULT 0,
                    "DifferentiationTip" TEXT NULL,
                    "Notes" TEXT NULL,
                    "CreatedAt" TEXT NOT NULL,
                    "UpdatedAt" TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS "IX_HomophoneGroups_Title" ON "HomophoneGroups" ("Title");
                CREATE INDEX IF NOT EXISTS "IX_HomophoneGroups_Type" ON "HomophoneGroups" ("Type");
                CREATE INDEX IF NOT EXISTS "IX_HomophoneGroups_DifficultyLevel" ON "HomophoneGroups" ("DifficultyLevel");
                CREATE INDEX IF NOT EXISTS "IX_HomophoneGroups_ExamTag" ON "HomophoneGroups" ("ExamTag");
                CREATE INDEX IF NOT EXISTS "IX_HomophoneGroups_CreatedAt" ON "HomophoneGroups" ("CreatedAt");

                CREATE TABLE IF NOT EXISTS "HomophoneItems" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_HomophoneItems" PRIMARY KEY,
                    "HomophoneGroupId" TEXT NOT NULL,
                    "Term" TEXT NOT NULL,
                    "NormalizedTerm" TEXT NOT NULL,
                    "PartOfSpeech" INTEGER NOT NULL DEFAULT 0,
                    "MeaningVi" TEXT NOT NULL,
                    "MeaningEn" TEXT NULL,
                    "PhoneticSpecific" TEXT NULL,
                    "ExampleSentence" TEXT NULL,
                    "ExampleTranslation" TEXT NULL,
                    "AudioPath" TEXT NULL,
                    "CreatedAt" TEXT NOT NULL,
                    "UpdatedAt" TEXT NOT NULL,
                    CONSTRAINT "FK_HomophoneItems_HomophoneGroups_HomophoneGroupId" FOREIGN KEY ("HomophoneGroupId") REFERENCES "HomophoneGroups" ("Id") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_HomophoneItems_HomophoneGroupId" ON "HomophoneItems" ("HomophoneGroupId");
                CREATE INDEX IF NOT EXISTS "IX_HomophoneItems_Term" ON "HomophoneItems" ("Term");
                CREATE INDEX IF NOT EXISTS "IX_HomophoneItems_NormalizedTerm" ON "HomophoneItems" ("NormalizedTerm");
                """;
            await _context.Database.ExecuteSqlRawAsync(createHomophonesTablesSql, cancellationToken);

            const string createRoadmapsTablesSql = """
                CREATE TABLE IF NOT EXISTS "StudyRoadmaps" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_StudyRoadmaps" PRIMARY KEY,
                    "Title" TEXT NOT NULL,
                    "Target" INTEGER NOT NULL,
                    "StartingScore" REAL NOT NULL,
                    "TargetScore" REAL NOT NULL,
                    "TargetDate" TEXT NOT NULL,
                    "IsActive" INTEGER NOT NULL DEFAULT 1,
                    "CreatedAt" TEXT NOT NULL,
                    "UpdatedAt" TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS "IX_StudyRoadmaps_Target" ON "StudyRoadmaps" ("Target");
                CREATE INDEX IF NOT EXISTS "IX_StudyRoadmaps_IsActive" ON "StudyRoadmaps" ("IsActive");
                CREATE INDEX IF NOT EXISTS "IX_StudyRoadmaps_CreatedAt" ON "StudyRoadmaps" ("CreatedAt");

                CREATE TABLE IF NOT EXISTS "RoadmapMilestones" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_RoadmapMilestones" PRIMARY KEY,
                    "RoadmapId" TEXT NOT NULL,
                    "Title" TEXT NOT NULL,
                    "Description" TEXT NULL,
                    "OrderIndex" INTEGER NOT NULL,
                    "TargetCompletionDate" TEXT NULL,
                    "IsCompleted" INTEGER NOT NULL DEFAULT 0,
                    "CreatedAt" TEXT NOT NULL,
                    "UpdatedAt" TEXT NOT NULL,
                    CONSTRAINT "FK_RoadmapMilestones_StudyRoadmaps_RoadmapId" FOREIGN KEY ("RoadmapId") REFERENCES "StudyRoadmaps" ("Id") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_RoadmapMilestones_RoadmapId" ON "RoadmapMilestones" ("RoadmapId");
                CREATE INDEX IF NOT EXISTS "IX_RoadmapMilestones_OrderIndex" ON "RoadmapMilestones" ("OrderIndex");

                CREATE TABLE IF NOT EXISTS "RoadmapNodes" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_RoadmapNodes" PRIMARY KEY,
                    "MilestoneId" TEXT NOT NULL,
                    "Title" TEXT NOT NULL,
                    "Description" TEXT NULL,
                    "Type" INTEGER NOT NULL,
                    "Status" INTEGER NOT NULL,
                    "OrderIndex" INTEGER NOT NULL,
                    "CanvasX" REAL NOT NULL,
                    "CanvasY" REAL NOT NULL,
                    "TargetItemCount" INTEGER NOT NULL,
                    "CompletedItemCount" INTEGER NOT NULL,
                    "EaseFactorWeight" REAL NOT NULL DEFAULT 2.5,
                    "ReferenceId" TEXT NULL,
                    "ReferenceName" TEXT NULL,
                    "CreatedAt" TEXT NOT NULL,
                    "UpdatedAt" TEXT NOT NULL,
                    CONSTRAINT "FK_RoadmapNodes_RoadmapMilestones_MilestoneId" FOREIGN KEY ("MilestoneId") REFERENCES "RoadmapMilestones" ("Id") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_RoadmapNodes_MilestoneId" ON "RoadmapNodes" ("MilestoneId");
                CREATE INDEX IF NOT EXISTS "IX_RoadmapNodes_Status" ON "RoadmapNodes" ("Status");
                CREATE INDEX IF NOT EXISTS "IX_RoadmapNodes_Type" ON "RoadmapNodes" ("Type");
                CREATE INDEX IF NOT EXISTS "IX_RoadmapNodes_OrderIndex" ON "RoadmapNodes" ("OrderIndex");
                """;
            await _context.Database.ExecuteSqlRawAsync(createRoadmapsTablesSql, cancellationToken);

            const string createPhrasesTableSql = """
                CREATE TABLE IF NOT EXISTS "ConversationPhrases" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_ConversationPhrases" PRIMARY KEY,
                    "Category" TEXT NOT NULL,
                    "ContextTag" TEXT NOT NULL DEFAULT '',
                    "PromptSentence" TEXT NOT NULL,
                    "PromptTranslation" TEXT NOT NULL,
                    "SampleResponse" TEXT NOT NULL,
                    "ResponseTranslation" TEXT NOT NULL,
                    "AdditionalSuggestions" TEXT NOT NULL DEFAULT '',
                    "CefrLevel" INTEGER NOT NULL DEFAULT 3,
                    "Register" INTEGER NOT NULL DEFAULT 0,
                    "ExamTarget" INTEGER NULL,
                    "KeyPhrases" TEXT NOT NULL DEFAULT '',
                    "FormalVariation" TEXT NOT NULL DEFAULT '',
                    "CasualVariation" TEXT NOT NULL DEFAULT '',
                    "CommonMistakesVi" TEXT NOT NULL DEFAULT '',
                    "IsFavorite" INTEGER NOT NULL DEFAULT 0,
                    "Status" INTEGER NOT NULL DEFAULT 0,
                    "EaseFactor" REAL NOT NULL DEFAULT 2.5,
                    "IntervalDays" INTEGER NOT NULL DEFAULT 0,
                    "Repetitions" INTEGER NOT NULL DEFAULT 0,
                    "Lapses" INTEGER NOT NULL DEFAULT 0,
                    "LastReviewedAt" TEXT NULL,
                    "NextReviewAt" TEXT NULL,
                    "LinkedWordId" TEXT NULL,
                    "NormalizedPrompt" TEXT NOT NULL DEFAULT '',
                    "NormalizedResponse" TEXT NOT NULL DEFAULT '',
                    "CreatedAt" TEXT NOT NULL,
                    "UpdatedAt" TEXT NOT NULL
                );
                """;
            await _context.Database.ExecuteSqlRawAsync(createPhrasesTableSql, cancellationToken);
            await EnsureConversationPhraseColumnsAndIndexesAsync(cancellationToken);

            const string createMemoryTipsTableSql = """
                CREATE TABLE IF NOT EXISTS "MemoryTips" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_MemoryTips" PRIMARY KEY,
                    "Title" TEXT NOT NULL,
                    "MnemonicHook" TEXT NOT NULL,
                    "Explanation" TEXT NOT NULL,
                    "Example" TEXT NULL,
                    "CommonTrap" TEXT NULL,
                    "Category" INTEGER NOT NULL,
                    "Technique" INTEGER NOT NULL,
                    "ExamTarget" INTEGER NULL,
                    "IsPinned" INTEGER NOT NULL DEFAULT 0,
                    "Tags" TEXT NULL,
                    "LinkedWordId" TEXT NULL,
                    "LinkedGrammarRuleId" TEXT NULL,
                    "CreatedAt" TEXT NOT NULL,
                    "UpdatedAt" TEXT NOT NULL,
                    CONSTRAINT "FK_MemoryTips_Words_LinkedWordId" FOREIGN KEY ("LinkedWordId") REFERENCES "Words" ("Id") ON DELETE SET NULL,
                    CONSTRAINT "FK_MemoryTips_GrammarRules_LinkedGrammarRuleId" FOREIGN KEY ("LinkedGrammarRuleId") REFERENCES "GrammarRules" ("Id") ON DELETE SET NULL
                );
                CREATE INDEX IF NOT EXISTS "IX_MemoryTips_Category" ON "MemoryTips" ("Category");
                CREATE INDEX IF NOT EXISTS "IX_MemoryTips_Technique" ON "MemoryTips" ("Technique");
                CREATE INDEX IF NOT EXISTS "IX_MemoryTips_IsPinned" ON "MemoryTips" ("IsPinned");
                CREATE INDEX IF NOT EXISTS "IX_MemoryTips_ExamTarget" ON "MemoryTips" ("ExamTarget");
                CREATE INDEX IF NOT EXISTS "IX_MemoryTips_LinkedWordId" ON "MemoryTips" ("LinkedWordId");
                CREATE INDEX IF NOT EXISTS "IX_MemoryTips_LinkedGrammarRuleId" ON "MemoryTips" ("LinkedGrammarRuleId");
                CREATE INDEX IF NOT EXISTS "IX_MemoryTips_CreatedAt" ON "MemoryTips" ("CreatedAt");
                CREATE INDEX IF NOT EXISTS "IX_MemoryTips_Category_IsPinned_CreatedAt" ON "MemoryTips" ("Category", "IsPinned", "CreatedAt");
                """;
            await _context.Database.ExecuteSqlRawAsync(createMemoryTipsTableSql, cancellationToken);

            // Ensure ReferenceName column exists on RoadmapNodes for existing databases
            using (var checkCmd = connection.CreateCommand())
            {
                checkCmd.CommandText = "PRAGMA table_info(\"RoadmapNodes\");";
                using var checkReader = await checkCmd.ExecuteReaderAsync(cancellationToken);
                bool hasReferenceName = false;
                while (await checkReader.ReadAsync(cancellationToken))
                {
                    if (string.Equals(checkReader.GetString(1), "ReferenceName", StringComparison.OrdinalIgnoreCase))
                    {
                        hasReferenceName = true;
                        break;
                    }
                }
                checkReader.Close();

                if (!hasReferenceName)
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        "ALTER TABLE \"RoadmapNodes\" ADD COLUMN \"ReferenceName\" TEXT NULL;",
                        cancellationToken);
                }
            }

            // Ensure FSRS Stability and Difficulty columns exist on ReviewCards for existing databases
            using (var checkRcCmd = connection.CreateCommand())
            {
                checkRcCmd.CommandText = "PRAGMA table_info(\"ReviewCards\");";
                using var rcReader = await checkRcCmd.ExecuteReaderAsync(cancellationToken);
                bool hasStability = false;
                bool hasDifficulty = false;
                while (await rcReader.ReadAsync(cancellationToken))
                {
                    var colName = rcReader.GetString(1);
                    if (string.Equals(colName, "Stability", StringComparison.OrdinalIgnoreCase))
                        hasStability = true;
                    else if (string.Equals(colName, "Difficulty", StringComparison.OrdinalIgnoreCase))
                        hasDifficulty = true;
                }
                rcReader.Close();

                if (!hasStability)
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        "ALTER TABLE \"ReviewCards\" ADD COLUMN \"Stability\" REAL NOT NULL DEFAULT 0.0;",
                        cancellationToken);
                }

                if (!hasDifficulty)
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        "ALTER TABLE \"ReviewCards\" ADD COLUMN \"Difficulty\" REAL NOT NULL DEFAULT 5.0;",
                        cancellationToken);
                }
            }

            // Deduplicate duplicate ExamTags and Topics if any exist in the database
            try
            {
                var allTags = await _context.ExamTags.ToListAsync(cancellationToken);
                var dupTagGroups = allTags
                    .GroupBy(t => t.Name.Trim().ToLowerInvariant())
                    .Where(g => g.Count() > 1)
                    .ToList();

                if (dupTagGroups.Count > 0)
                {
                    _logger.LogInformation("Deduplicating {Count} duplicate ExamTag groups in database...", dupTagGroups.Count);
                    foreach (var group in dupTagGroups)
                    {
                        var primary = group.First();
                        var duplicates = group.Skip(1).ToList();
                        var dupIds = duplicates.Select(d => d.Id).ToList();

                        var wordExamTags = await _context.WordExamTags
                            .Where(wet => dupIds.Contains(wet.ExamTagId))
                            .ToListAsync(cancellationToken);

                        foreach (var wet in wordExamTags)
                        {
                            bool alreadyLinked = await _context.WordExamTags
                                .AnyAsync(w => w.WordId == wet.WordId && w.ExamTagId == primary.Id, cancellationToken);

                            if (alreadyLinked)
                            {
                                _context.WordExamTags.Remove(wet);
                            }
                            else
                            {
                                wet.ExamTagId = primary.Id;
                            }
                        }

                        _context.ExamTags.RemoveRange(duplicates);
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }

                var allTopicsList = await _context.Topics.ToListAsync(cancellationToken);
                var dupTopicGroups = allTopicsList
                    .GroupBy(t => t.Name.Trim().ToLowerInvariant())
                    .Where(g => g.Count() > 1)
                    .ToList();

                if (dupTopicGroups.Count > 0)
                {
                    _logger.LogInformation("Deduplicating {Count} duplicate Topic groups in database...", dupTopicGroups.Count);
                    foreach (var group in dupTopicGroups)
                    {
                        var primary = group.First();
                        var duplicates = group.Skip(1).ToList();
                        var dupIds = duplicates.Select(d => d.Id).ToList();

                        var wordTopics = await _context.WordTopics
                            .Where(wt => dupIds.Contains(wt.TopicId))
                            .ToListAsync(cancellationToken);

                        foreach (var wt in wordTopics)
                        {
                            bool alreadyLinked = await _context.WordTopics
                                .AnyAsync(w => w.WordId == wt.WordId && w.TopicId == primary.Id, cancellationToken);

                            if (alreadyLinked)
                            {
                                _context.WordTopics.Remove(wt);
                            }
                            else
                            {
                                wt.TopicId = primary.Id;
                            }
                        }

                        _context.Topics.RemoveRange(duplicates);
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Tag/Topic deduplication encountered an issue.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Schema compatibility check encountered an issue (can be ignored if table does not exist yet).");
        }
    }

}
