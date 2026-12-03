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
    private readonly LexoraDbContext _context;
    private readonly ILogger<SqliteDatabaseInitializer> _logger;

    public SqliteDatabaseInitializer(LexoraDbContext context, ILogger<SqliteDatabaseInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        const int maxRetries = 3;
        int attempt = 0;

        while (true)
        {
            attempt++;
            try
            {
                _logger.LogInformation("Ensuring SQLite database is created (attempt {Attempt}/{MaxRetries})...", attempt, maxRetries);
                await _context.Database.EnsureCreatedAsync(cancellationToken);

                // Configure optimal client SQLite PRAGMAs for high performance and lock resilience
                await _context.Database.ExecuteSqlRawAsync(
                    "PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL; PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 15000; PRAGMA cache_size = -8000; PRAGMA temp_store = MEMORY; PRAGMA mmap_size = 30000000;",
                    cancellationToken);

                await EnsureSchemaCompatibilityAsync(cancellationToken);
                await VersionedSqliteMigrator.MigrateToLatestAsync(_context, _logger, cancellationToken);

                if (!await _context.Words.AnyAsync(cancellationToken))
                {
                    _logger.LogInformation("Seeding initial starter pack data...");
                    await SeedInitialDataAsync(cancellationToken);
                }

                if (!await _context.HomophoneGroups.AnyAsync(cancellationToken))
                {
                    _logger.LogInformation("Seeding starter homophones and phonetic confusions...");
                    await SeedHomophoneStarterDataAsync(cancellationToken);
                }

                if (!await _context.ConversationPhrases.AnyAsync(cancellationToken))
                {
                    _logger.LogInformation("Seeding starter conversation phrases and common scenarios...");
                    await SeedEnrichedPhraseStarterDataAsync(cancellationToken);
                }

                if (!await _context.MemoryTips.AnyAsync(cancellationToken))
                {
                    _logger.LogInformation("Seeding starter memory tips and exam mnemonics...");
                    await SeedMemoryTipsStarterDataAsync(cancellationToken);
                }

                _logger.LogInformation("SQLite database initialized successfully.");
                break;
            }
            catch (SqliteException ex) when (attempt < maxRetries && (ex.SqliteErrorCode == 5 || ex.Message.Contains("busy", StringComparison.OrdinalIgnoreCase) || ex.Message.Contains("locked", StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning(ex, "SQLite database busy/locked on initialization attempt {Attempt}/{MaxRetries}. Retrying after backoff...", attempt, maxRetries);
                SqliteConnection.ClearAllPools();
                await Task.Delay(250 * attempt, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while initializing the SQLite database on attempt {Attempt}.", attempt);
                throw;
            }
        }
    }
}
