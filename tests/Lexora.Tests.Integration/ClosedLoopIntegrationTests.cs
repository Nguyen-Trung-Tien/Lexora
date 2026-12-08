using FluentAssertions;
using Lexora.Application.DTOs.Learning;
using Lexora.Application.Services.Learning;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;
using Lexora.Infrastructure.Data;
using Lexora.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Tests.Integration;

public sealed class ClosedLoopIntegrationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly LexoraDbContext _context;
    private readonly ClosedLoopService _service;

    public ClosedLoopIntegrationTests()
    {
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<LexoraDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new LexoraDbContext(options);
        _context.Database.EnsureCreated();

        var signalRepo = new LearningSignalRepository(_context);
        var reviewRepo = new ReviewRepository(_context);
        var vocabRepo = new VocabularyRepository(_context);
        var storageRepo = new LearningStorageRepository(_context);
        var unitOfWork = new UnitOfWork(_context);

        _service = new ClosedLoopService(signalRepo, reviewRepo, vocabRepo, storageRepo, unitOfWork);
    }

    [Fact]
    public async Task RecordMistakeAndCleanRecall_PersistsSignalsAndUpdatesAtRiskAtomicallyInSqlite()
    {
        var word = new Word
        {
            Term = "ephemeral",
            NormalizedTerm = "ephemeral",
            Level = CefrLevel.C1,
            Meanings = [new WordMeaning { DefinitionVi = "ngan ngui" }]
        };
        var card = new ReviewCard
        {
            Word = word,
            WordId = word.Id,
            Status = LearningStatus.Mastered,
            NextReviewAt = DateTime.UtcNow.AddDays(10)
        };

        _context.Words.Add(word);
        _context.ReviewCards.Add(card);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        // 1st mistake
        var first = await _service.RecordMistakeAsync(new LearningSignalInputDto(
            "PracticeQuiz", "Word", word.Id, EnqueueToSmartReview: true, EnqueueToLearningStorage: true));
        first.IsSuccess.Should().BeTrue();
        first.Value.IsAtRisk.Should().BeFalse();
        first.Value.AddedToLearningStorage.Should().BeTrue();

        // 2nd mistake within 7 days -> promotes to AtRisk
        var second = await _service.RecordMistakeAsync(new LearningSignalInputDto(
            "AdaptiveCAT", "Word", word.Id, EnqueueToSmartReview: true));
        second.IsSuccess.Should().BeTrue();
        second.Value.IsAtRisk.Should().BeTrue();
        second.Value.RecentErrorCount7Days.Should().Be(2);

        var atRisk = await _service.GetAtRiskItemsAsync();
        atRisk.IsSuccess.Should().BeTrue();
        atRisk.Value.Should().ContainSingle(i => i.WordId == word.Id);

        // 2 consecutive clean recalls -> clears AtRisk & resolves signals
        var recall1 = await _service.RecordCleanRecallAsync(word.Id);
        recall1.IsSuccess.Should().BeTrue();
        recall1.Value.Should().BeFalse(); // still at risk after 1

        var recall2 = await _service.RecordCleanRecallAsync(word.Id);
        recall2.IsSuccess.Should().BeTrue();
        recall2.Value.Should().BeTrue(); // cleared after 2

        var atRiskAfter = await _service.GetAtRiskItemsAsync();
        atRiskAfter.Value.Should().BeEmpty();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
