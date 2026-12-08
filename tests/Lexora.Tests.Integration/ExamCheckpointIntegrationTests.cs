using FluentAssertions;
using Lexora.Application.DTOs.Test;
using Lexora.Application.Services.Learning;
using Lexora.Application.Services.Test;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;
using Lexora.Infrastructure.Data;
using Lexora.Infrastructure.Repositories;
using Lexora.Infrastructure.Services.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Tests.Integration;

public sealed class ExamCheckpointIntegrationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly LexoraDbContext _context;
    private readonly string _checkpointDir;
    private readonly ExamSimulationService _examService;

    public ExamCheckpointIntegrationTests()
    {
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<LexoraDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new LexoraDbContext(options);
        _context.Database.EnsureCreated();

        _checkpointDir = Path.Combine(Path.GetTempPath(), $"lexora_exam_int_{Guid.NewGuid():N}");

        var vocabRepo = new VocabularyRepository(_context);
        var reviewRepo = new ReviewRepository(_context);
        var signalRepo = new LearningSignalRepository(_context);
        var storageRepo = new LearningStorageRepository(_context);
        var uow = new UnitOfWork(_context);
        var closedLoop = new ClosedLoopService(signalRepo, reviewRepo, vocabRepo, storageRepo, uow);

        _examService = new ExamSimulationService(vocabRepo, new FileSystemGuard(), closedLoop, _checkpointDir);
    }

    [Fact]
    public async Task ExamSimulation_EndToEnd_SavesCheckpointRecoversAndFeedsClosedLoop()
    {
        var w1 = new Word { Term = "pragmatic", NormalizedTerm = "pragmatic", Level = CefrLevel.B2, Meanings = [new WordMeaning { DefinitionVi = "thuc te" }] };
        var w2 = new Word { Term = "ambiguous", NormalizedTerm = "ambiguous", Level = CefrLevel.C1, Meanings = [new WordMeaning { DefinitionVi = "mo ho" }] };
        var w3 = new Word { Term = "eloquent", NormalizedTerm = "eloquent", Level = CefrLevel.C1, Meanings = [new WordMeaning { DefinitionVi = "hung bien" }] };

        _context.Words.AddRange(w1, w2, w3);
        _context.ReviewCards.AddRange(
            new ReviewCard { Word = w1, WordId = w1.Id },
            new ReviewCard { Word = w2, WordId = w2.Id },
            new ReviewCard { Word = w3, WordId = w3.Id });
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var start = await _examService.StartExamAsync(new ExamSimulationConfigDto(ExamType.Toeic, QuestionCount: 3, DurationMinutes: 5));
        start.IsSuccess.Should().BeTrue();
        start.Value.Questions.Should().HaveCount(3);

        var checkpoint = new ExamCheckpointDto(
            start.Value.SessionId,
            ExamType.Toeic,
            RemainingSeconds: 210,
            CurrentQuestionIndex: 2,
            SavedAtUtc: DateTime.UtcNow,
            Questions: start.Value.Questions,
            SelectedAnswers: new Dictionary<int, int>
            {
                [0] = start.Value.Questions[0].CorrectOptionIndex,
                [1] = (start.Value.Questions[1].CorrectOptionIndex + 1) % start.Value.Questions[1].Options.Count,
                [2] = start.Value.Questions[2].CorrectOptionIndex
            });

        (await _examService.SaveCheckpointAsync(checkpoint)).IsSuccess.Should().BeTrue();
        var recovered = await _examService.TryRecoverLatestCheckpointAsync();
        recovered.IsSuccess.Should().BeTrue();
        recovered.Value.Should().NotBeNull();

        var result = await _examService.CompleteExamAsync(recovered.Value!, start.Value.DurationSeconds);
        result.IsSuccess.Should().BeTrue();
        result.Value.CorrectCount.Should().Be(2);
        result.Value.WeakWordIds.Should().HaveCount(1);
        result.Value.CefrWeaknesses.Should().NotBeEmpty();

        var signals = await _context.LearningSignals.ToListAsync();
        signals.Should().ContainSingle(s => s.SourceModule == "ExamSimulation");
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
        try
        {
            if (Directory.Exists(_checkpointDir))
                Directory.Delete(_checkpointDir, recursive: true);
        }
        catch { }
    }
}
