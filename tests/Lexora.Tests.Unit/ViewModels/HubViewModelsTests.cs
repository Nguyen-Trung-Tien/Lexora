using FluentAssertions;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Controls.Shared;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Moq;

namespace Lexora.Tests.Unit.ViewModels;

public class HubViewModelsTests
{
    private sealed class SyncDispatcherService : IDispatcherService
    {
        public Task EnsureOnUIThreadAsync() => Task.CompletedTask;
    }

    private static LocalizationService CreateLocalization() => new();

    private static Mock<IUserPreferencesService> CreatePreferencesMock()
    {
        var mock = new Mock<IUserPreferencesService>();
        mock.Setup(p => p.GetPreferences()).Returns(new UserPreferences());
        return mock;
    }

    [Fact]
    public async Task Hub1_DashboardViewModel_LoadDashboardAndDispose_ShouldSucceed()
    {
        var summary = new DashboardSummaryDto(10, 5, 2, 1, 2, 3, 7, 14, 85.0, 5);
        var statsMock = new Mock<IStatisticsService>();
        statsMock.Setup(s => s.GetDetailedAnalyticsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DetailedAnalyticsDto(
                summary,
                new List<LearningStatusDistributionDto>(),
                new List<ExamProgressDto>(),
                new List<CefrLevelDistributionDto>(),
                new List<PosDistributionDto>(),
                new List<TopicProgressDto>(),
                new List<StudyHistoryDayDto>(),
                new List<RetentionCurvePointDto>(),
                new List<StudySessionDto>()));

        statsMock.Setup(s => s.GetLearningIntelligenceReportAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LearningIntelligenceReportDto(
                85.0, 2.5, 14,
                Array.Empty<TimeOfDayEfficiencyDto>(),
                Array.Empty<WeeklyMasteryVelocityDto>(),
                Array.Empty<ExamReadinessIndexDto>(),
                Array.Empty<MemoryHealthSegmentDto>(),
                Array.Empty<RetentionCurvePointDto>(),
                "Tiếp tục duy trì", "Keep it up"));
        statsMock.Setup(s => s.GetActivityHeatmapAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<StudyHistoryDayDto>());

        var advisorMock = new Mock<IStudyAdvisorService>();
        advisorMock.Setup(a => a.GetDailyAdviceAsync(It.IsAny<DashboardSummaryDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StudyAdviceSummaryDto(
                3, 2, 1, 88.0, StudyAdviceActionType.UrgentReview,
                "Ôn tập ngay", "Review due cards",
                "Có 3 thẻ cần ôn", "3 cards due",
                "Bắt đầu", "Start",
                null));
        advisorMock.Setup(a => a.Get7DayForecastAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WorkloadForecastDto(Array.Empty<DailyForecastItemDto>(), 0, 0, "-"));
        advisorMock.Setup(a => a.GetTimeBudgetPlanAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TimeBudgetPlanDto(15, 3, 0, 5, 8, 70.0, "15 phút", "15 mins"));

        var navMock = new Mock<INavigationService>();
        using var vm = new DashboardViewModel(
            statsMock.Object,
            navMock.Object,
            CreateLocalization(),
            advisorMock.Object);

        await vm.LoadDashboardAsync();

        vm.IsLoading.Should().BeFalse();
        vm.LoadError.Should().BeNull();
        vm.DailyAdvice.Should().NotBeNull();
        vm.DailyAdvice!.AdviceTitleEn.Should().Be("Review due cards");
    }

    [Fact]
    public async Task Hub2_VocabularyViewModel_InitializeAndDispose_ShouldPopulateState()
    {
        var vocabMock = new Mock<IVocabularyService>();
        vocabMock.Setup(v => v.GetAllTopicsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<TopicDto>());
        vocabMock.Setup(v => v.GetAllExamTagsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ExamTagDto>());
        vocabMock.Setup(v => v.GetContextUnitsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ContextUnitDto>());
        vocabMock.Setup(v => v.SearchWordsAsync(
                It.IsAny<string?>(), It.IsAny<CefrLevel?>(), It.IsAny<PartOfSpeech?>(),
                It.IsAny<Guid?>(), It.IsAny<ExamType?>(), It.IsAny<LearningStatus?>(),
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<bool>(),
                It.IsAny<bool?>(), It.IsAny<bool?>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WordDto>());

        using var vm = new VocabularyViewModel(
            vocabMock.Object,
            new Mock<IReviewService>().Object,
            new Mock<IExportImportService>().Object,
            new Mock<IAudioPlayerService>().Object,
            new Mock<IFuzzySearchService>().Object,
            CreateLocalization(),
            CreatePreferencesMock().Object,
            dispatcherService: new SyncDispatcherService());

        await vm.InitializeAsync();

        vm.IsLoading.Should().BeFalse();
        vm.CollectionState.Should().Be(CollectionViewState.Empty);
    }

    [Fact]
    public async Task Hub3_ReviewViewModel_InitializeWithEmptyQueueAndDispose_ShouldCompleteCleanly()
    {
        var reviewMock = new Mock<IReviewService>();
        reviewMock.Setup(r => r.GetDueCardsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ReviewCardDto>());
        reviewMock.Setup(r => r.GetRecentLogsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<StudyLogDto>());
        reviewMock.Setup(r => r.GetRecentSessionsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<StudySessionDto>());

        using var vm = new ReviewViewModel(
            reviewMock.Object,
            new Mock<IAudioPlayerService>().Object,
            CreatePreferencesMock().Object,
            new Mock<IVocabularyService>().Object,
            CreateLocalization());

        await vm.InitializeAsync();

        vm.IsLoading.Should().BeFalse();
        vm.CurrentCard.Should().BeNull();
    }

    [Fact]
    public async Task Hub4_TestViewModel_InitializeAndDispose_ShouldLoadSetupMetadata()
    {
        var vocabMock = new Mock<IVocabularyService>();
        vocabMock.Setup(v => v.GetAllTopicsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<TopicDto>());

        using var vm = new TestViewModel(
            new Mock<ITestService>().Object,
            vocabMock.Object,
            new Mock<IReviewService>().Object,
            new Mock<IAudioPlayerService>().Object,
            new Mock<INavigationService>().Object,
            CreateLocalization(),
            CreatePreferencesMock().Object);

        await vm.InitializeAsync();

        vm.StatusSeverity.Should().Be(TestStatusSeverity.Informational);
        vm.ExamTypes.Should().NotBeEmpty();
        vm.CefrLevels.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Hub5_GrammarViewModel_InitializeAndDispose_ShouldPopulateFilters()
    {
        var grammarMock = new Mock<IGrammarService>();
        grammarMock.Setup(g => g.GetAllTopicsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        grammarMock.Setup(g => g.GetPagedRulesAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CefrLevel?>(), It.IsAny<ExamType?>(),
                It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GrammarPagedResultDto(Array.Empty<GrammarRuleDto>(), 0, 1, 50));

        using var vm = new GrammarViewModel(
            grammarMock.Object,
            new Mock<IGrammarExportImportService>().Object,
            CreateLocalization(),
            dispatcherService: new SyncDispatcherService());

        await vm.InitializeAsync();

        vm.IsLoading.Should().BeFalse();
        vm.CefrLevels.Should().NotBeEmpty();
        vm.ExamTypes.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Hub6_RoadmapViewModel_InitializeAndDispose_ShouldHandleNoActiveRoadmap()
    {
        var roadmapMock = new Mock<IRoadmapService>();
        roadmapMock.Setup(r => r.GetActiveRoadmapAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudyRoadmapDto?)null);

        using var vm = new RoadmapViewModel(
            roadmapMock.Object,
            new Mock<INavigationService>().Object,
            CreateLocalization(),
            CreatePreferencesMock().Object);

        await vm.InitializeAsync();

        vm.HasActiveRoadmap.Should().BeFalse();
        vm.ActiveRoadmap.Should().BeNull();
    }
}
