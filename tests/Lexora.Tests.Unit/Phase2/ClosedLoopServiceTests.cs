using FluentAssertions;
using Lexora.Application.DTOs.Learning;
using Lexora.Application.Services.Learning;
using Lexora.Domain.Common;
using Lexora.Domain.Entities;
using Lexora.Domain.Entities.Learning;
using Lexora.Domain.Enums;
using Lexora.Domain.Interfaces;
using Moq;

namespace Lexora.Tests.Unit.Phase2;

public class ClosedLoopServiceTests
{
    private readonly Mock<ILearningSignalRepository> _signalRepo = new();
    private readonly Mock<IReviewRepository> _reviewRepo = new();
    private readonly Mock<IVocabularyRepository> _vocabRepo = new();
    private readonly Mock<ILearningStorageRepository> _storageRepo = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private ClosedLoopService CreateSut() => new(
        _signalRepo.Object,
        _reviewRepo.Object,
        _vocabRepo.Object,
        _storageRepo.Object,
        _uow.Object);

    [Fact]
    public async Task RecordMistakeAsync_WhenSecondErrorIn7Days_PromotesCardToAtRiskAndQueuesSmartReview()
    {
        var wordId = Guid.NewGuid();
        var card = new ReviewCard { Id = Guid.NewGuid(), WordId = wordId, Status = LearningStatus.Mastered, IsAtRisk = false };

        _signalRepo.Setup(r => r.CountUnresolvedSignalsAsync("Word", wordId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _reviewRepo.Setup(r => r.GetByWordIdAsync(wordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        var sut = CreateSut();
        var result = await sut.RecordMistakeAsync(new LearningSignalInputDto("PracticeQuiz", "Word", wordId));

        result.IsSuccess.Should().BeTrue();
        result.Value.IsAtRisk.Should().BeTrue();
        result.Value.QueuedForSmartReview.Should().BeTrue();
        result.Value.RecentErrorCount7Days.Should().Be(2);
        card.IsAtRisk.Should().BeTrue();
        card.Status.Should().Be(LearningStatus.Learning);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RecordMistakeAsync_WhenDictationBelow70Percent_PromotesImmediately()
    {
        var wordId = Guid.NewGuid();
        var card = new ReviewCard { Id = Guid.NewGuid(), WordId = wordId, IsAtRisk = false };

        _signalRepo.Setup(r => r.CountUnresolvedSignalsAsync("Word", wordId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _reviewRepo.Setup(r => r.GetByWordIdAsync(wordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        var sut = CreateSut();
        var result = await sut.RecordMistakeAsync(new LearningSignalInputDto(
            "ListeningDictation", "Word", wordId, DictationScorePercent: 55.0));

        result.IsSuccess.Should().BeTrue();
        result.Value.IsAtRisk.Should().BeTrue();
    }

    [Fact]
    public async Task RecordCleanRecallAsync_AfterTwoConsecutiveCleanRecalls_ClearsAtRisk()
    {
        var wordId = Guid.NewGuid();
        var card = new ReviewCard { Id = Guid.NewGuid(), WordId = wordId, IsAtRisk = true, ConsecutiveCleanRecalls = 1 };
        var signal = new LearningSignal { Id = Guid.NewGuid(), TargetEntityType = "Word", TargetEntityId = wordId, IsResolved = false };

        _reviewRepo.Setup(r => r.GetByWordIdAsync(wordId, It.IsAny<CancellationToken>())).ReturnsAsync(card);
        _signalRepo.Setup(r => r.GetRecentSignalsForTargetAsync("Word", wordId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LearningSignal> { signal });

        var sut = CreateSut();
        var result = await sut.RecordCleanRecallAsync(wordId);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
        card.IsAtRisk.Should().BeFalse();
        signal.IsResolved.Should().BeTrue();
    }

    [Fact]
    public async Task RecordMistakeAsync_WhenInputInvalid_ReturnsValidationEmptyInput()
    {
        var sut = CreateSut();
        var result = await sut.RecordMistakeAsync(new LearningSignalInputDto("", "Word", Guid.Empty));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.ValidationEmptyInput);
    }
}
