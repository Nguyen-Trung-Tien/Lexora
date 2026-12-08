using FluentAssertions;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;
using Lexora.Infrastructure.Data;
using Lexora.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Tests.Integration;

public class SqliteConcurrencyAndLockingTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public SqliteConcurrencyAndLockingTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"lexora-wal-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "lexora.db");
    }

    private DbContextOptions<LexoraDbContext> CreateOptions()
        => new DbContextOptionsBuilder<LexoraDbContext>()
            .UseSqlite($"Data Source={_dbPath};Default Timeout=15;Foreign Keys=True;")
            .AddInterceptors(new SqlitePragmaConnectionInterceptor())
            .Options;

    [Fact]
    public async Task WalConcurrency_ConcurrentReadersAndWriters_ShouldNotThrowDatabaseLocked()
    {
        await using (var initCtx = new LexoraDbContext(CreateOptions()))
        {
            await initCtx.Database.EnsureCreatedAsync();
            initCtx.Words.Add(new Word { Term = "seed-word", Level = CefrLevel.B1 });
            await initCtx.SaveChangesAsync();
        }

        var tasks = Enumerable.Range(0, 8).Select(async i =>
        {
            await using var ctx = new LexoraDbContext(CreateOptions());
            if (i % 2 == 0)
            {
                var count = await ctx.Words.AsNoTracking().CountAsync();
                count.Should().BeGreaterThanOrEqualTo(1);
            }
            else
            {
                ctx.Words.Add(new Word { Term = $"concurrent-{i}", Level = CefrLevel.B2 });
                await ctx.SaveChangesAsync();
            }
        });

        await Task.WhenAll(tasks);

        await using var verifyCtx = new LexoraDbContext(CreateOptions());
        (await verifyCtx.Words.CountAsync()).Should().Be(5);
    }

    [Fact]
    public async Task AtomicTransaction_WhenFailureOccursMidCommit_ShouldRollbackAllChanges()
    {
        await using var ctx = new LexoraDbContext(CreateOptions());
        await ctx.Database.EnsureCreatedAsync();

        var uow = new UnitOfWork(ctx);
        await uow.BeginTransactionAsync();
        ctx.Words.Add(new Word { Term = "atomic-temp", Level = CefrLevel.A2 });
        await ctx.SaveChangesAsync();

        await uow.RollbackTransactionAsync();

        ctx.ChangeTracker.Clear();
        (await ctx.Words.AnyAsync(w => w.Term == "atomic-temp")).Should().BeFalse();
    }

    [Fact]
    public async Task OptimisticLocking_UpdatingDeletedEntity_ShouldThrowDbUpdateConcurrencyException()
    {
        var wordId = Guid.NewGuid();
        await using (var seedCtx = new LexoraDbContext(CreateOptions()))
        {
            await seedCtx.Database.EnsureCreatedAsync();
            seedCtx.Words.Add(new Word { Id = wordId, Term = "ephemeral", Level = CefrLevel.C1 });
            await seedCtx.SaveChangesAsync();
        }

        await using var ctx1 = new LexoraDbContext(CreateOptions());
        await using var ctx2 = new LexoraDbContext(CreateOptions());

        var wordInCtx1 = await ctx1.Words.SingleAsync(w => w.Id == wordId);
        var wordInCtx2 = await ctx2.Words.SingleAsync(w => w.Id == wordId);

        // ctx2 deletes the row first
        ctx2.Words.Remove(wordInCtx2);
        await ctx2.SaveChangesAsync();

        // ctx1 attempts to update the stale entity -> EF Core detects 0 affected rows
        wordInCtx1.Term = "ephemeral-updated";
        var act = async () => await ctx1.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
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
