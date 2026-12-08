using FluentAssertions;
using Lexora.Application.DTOs.Learning;
using Lexora.Application.DTOs.Test;
using Lexora.Application.Interfaces.Learning;
using Lexora.Application.Services.Test;
using Lexora.Domain.Common;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;
using Lexora.Domain.Interfaces;
using Lexora.Infrastructure.Services.Security;
using Moq;

namespace Lexora.Tests.Unit.Phase2;

public sealed class ExamSimulationServiceTests : IDisposable
{
    private readonly string _checkpointDir;
    private readonly Mock<IVocabularyRepository> _vocabRepo = new();
    private readonly Mock<IClosedLoopService> _closedLoop = new();

    public ExamSimulationServiceTests()
    {
        _checkpointDir = Path.Combine(Path.GetTempPath(), $"lexora_exam_unit_{Guid.NewGuid():N}");
    }

    private ExamSimulationService CreateSut() => new(
        _vocabRepo.Object,
        new FileSystemGuard(),
        _closedLoop.Object,
        _checkpointDir);

    [Fact]
    public async Task SaveAndRecoverCheckpointAsync_RoundTripsSessionAndDeletesOnComplete()
    {
        var word1 = new Word { Id = Guid.NewGuid(), Term = "ubiquitous", Level = CefrLevel.C1, Meanings = [new WordMeaning { DefinitionVi = "pho bien" }] };
        var word2 = new Word { Id = Guid.NewGuid(), Term = "resilient", Level = CefrLevel.B2, Meanings = [new WordMeaning { DefinitionVi = "kien cuong" }] };

        _vocabRepo.Setup(r => r.SearchAsync(
                It.IsAny<string?>(), It.IsAny<CefrLevel?>(), It.IsAny<PartOfSpeech?>(), It.IsAny<Guid?>(), It.IsAny<ExamType?>(),
                It.IsAny<LearningStatus?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Word> { word1, word2 });

        _closedLoop.Setup(c => c.RecordMistakeAsync(It.IsAny<LearningSignalInputDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ClosedLoopOutcomeDto, AppError>.Success(
                new ClosedLoopOutcomeDto(Guid.NewGuid(), word2.Id, false, true, false, 1)));

        var sut = CreateSut();
        var startResult = await sut.StartExamAsync(new ExamSimulationConfigDto(ExamType.Ielts, QuestionCount: 2, DurationMinutes: 10));
        startResult.IsSuccess.Should().BeTrue();

        var session = startResult.Value;
        var checkpoint = new ExamCheckpointDto(
            session.SessionId,
            session.ExamType,
            RemainingSeconds: 420,
            CurrentQuestionIndex: 1,
            SavedAtUtc: DateTime.UtcNow,
            Questions: session.Questions,
            SelectedAnswers: new Dictionary<int, int>
            {
                [0] = session.Questions[0].CorrectOptionIndex,
                [1] = (session.Questions[1].CorrectOptionIndex + 1) % session.Questions[1].Options.Count
            });

        var saveResult = await sut.SaveCheckpointAsync(checkpoint);
        saveResult.IsSuccess.Should().BeTrue();

        var recovered = await sut.TryRecoverLatestCheckpointAsync();
        recovered.IsSuccess.Should().BeTrue();
        recovered.Value.Should().NotBeNull();
        recovered.Value!.SessionId.Should().Be(session.SessionId);
        recovered.Value.RemainingSeconds.Should().Be(420);

        var completeResult = await sut.CompleteExamAsync(recovered.Value, session.DurationSeconds);
        completeResult.IsSuccess.Should().BeTrue();
        completeResult.Value.CorrectCount.Should().Be(1);
        completeResult.Value.ScorePercent.Should().Be(50.0);
        completeResult.Value.WeakWordIds.Should().HaveCount(1);

        var afterComplete = await sut.TryRecoverLatestCheckpointAsync();
        afterComplete.IsSuccess.Should().BeTrue();
        afterComplete.Value.Should().BeNull();
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_checkpointDir))
                Directory.Delete(_checkpointDir, recursive: true);
        }
        catch { }
    }
}
