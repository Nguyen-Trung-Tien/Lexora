using FluentAssertions;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Moq;

namespace Lexora.Tests.Unit.ViewModels;

public class FeatureParityBulkDeleteTests
{
    private sealed class SyncDispatcherService : IDispatcherService
    {
        public Task EnsureOnUIThreadAsync() => Task.CompletedTask;
    }

    private static VocabularyViewModel CreateVocabularyViewModel(Mock<IVocabularyService> vocabMock)
    {
        var prefsMock = new Mock<IUserPreferencesService>();
        prefsMock.Setup(p => p.GetPreferences()).Returns(new UserPreferences());

        return new VocabularyViewModel(
            vocabMock.Object,
            new Mock<IReviewService>().Object,
            new Mock<IExportImportService>().Object,
            new Mock<IAudioPlayerService>().Object,
            new Mock<IFuzzySearchService>().Object,
            new LocalizationService(),
            prefsMock.Object,
            dispatcherService: new SyncDispatcherService());
    }

    [Fact]
    public async Task VocabularyViewModel_DeleteSelectedContextUnitsAsync_DeletesSelectedTopics()
    {
        var t1 = Guid.NewGuid();
        var t2 = Guid.NewGuid();
        var vocabMock = new Mock<IVocabularyService>();
        vocabMock.Setup(s => s.DeleteTopicsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        using var vm = CreateVocabularyViewModel(vocabMock);
        var deleted = await vm.DeleteSelectedContextUnitsAsync([t1, t2]);

        deleted.Should().Be(2);
        vocabMock.Verify(s => s.DeleteTopicsAsync(
            It.Is<IEnumerable<Guid>>(ids => ids.Contains(t1) && ids.Contains(t2)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VocabularyViewModel_DeleteSelectedWordsAsync_DeletesSelectedWords()
    {
        var w1 = Guid.NewGuid();
        var w2 = Guid.NewGuid();
        var vocabMock = new Mock<IVocabularyService>();
        vocabMock.Setup(s => s.DeleteWordsAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IProgress<ProgressReport>?>()))
            .ReturnsAsync(2);

        using var vm = CreateVocabularyViewModel(vocabMock);
        var deleted = await vm.DeleteSelectedWordsAsync([w1, w2]);

        deleted.Should().Be(2);
        vocabMock.Verify(s => s.DeleteWordsAsync(
            It.Is<IEnumerable<Guid>>(ids => ids.Contains(w1) && ids.Contains(w2)),
            It.IsAny<CancellationToken>(),
            It.IsAny<IProgress<ProgressReport>?>()), Times.Once);
    }
}
