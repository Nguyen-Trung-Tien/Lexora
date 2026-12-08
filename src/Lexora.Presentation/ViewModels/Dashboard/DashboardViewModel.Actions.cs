using CommunityToolkit.Mvvm.Input;
using Lexora.Application.DTOs;
using Lexora.Application.DTOs.Learning;
using Lexora.Domain.Common;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.Views;
using Lexora.Presentation.Views.Lexicon;

namespace Lexora.Presentation.ViewModels;

public partial class DashboardViewModel
{
    private bool _hasLoadedOnce;

    [RelayCommand]
    public async Task LoadDashboardAsync(CancellationToken cancellationToken = default)
    {
        if (_isLoadingDashboard) return;
        _isLoadingDashboard = true;
        if (!_hasLoadedOnce)
        {
            IsLoading = true;
        }
        LoadError = null;

        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = _loadCts.Token;

        try
        {
            var analytics = await _statsService.GetDetailedAnalyticsAsync(token);
            DailyAdvice = await _advisorService.GetDailyAdviceAsync(analytics.Summary, token);
            WorkloadForecast = await _advisorService.Get7DayForecastAsync(token);
            TimeBudgetPlan = await _advisorService.GetTimeBudgetPlanAsync(SelectedBudgetMinutes, token);
            UpdateTimeBudgetText();
            if (_reviewService != null)
            {
                Workload14DaysList = await _reviewService.Get14DayWorkloadSimulationAsync(token);
            }
            IntelligenceReport = await _statsService.GetLearningIntelligenceReportAsync(token);

            UpdateAdviceDisplay();
            UpdateForecastDisplay();
            UpdateIntelligenceDisplay();

            var summary = analytics.Summary;

            TotalWords = summary.TotalWords;
            DueToday = summary.DueReviewsToday;
            Mastered = summary.TotalMastered;
            LearningCount = summary.TotalLearning + summary.TotalRemembered;
            StreakDays = summary.CurrentStreakDays;
            LongestStreakDays = summary.LongestStreakDays;
            AccuracyRate = summary.AccuracyRate;
            StudiedTodayCount = summary.StudiedTodayCount;

            _rawStatusBreakdown = analytics.StatusBreakdown;
            _rawExamProgress = analytics.ExamProgress;
            _rawCefrDistribution = analytics.CefrDistribution;
            _rawPosDistribution = analytics.PosDistribution;
            _rawHeatmap = analytics.Last30DaysHeatmap;
            _rawRecentSessions = analytics.RecentSessions;

            UpdateLocalizedStatusAndExams();
            UpdateLocalizedDistributions();
            UpdateLocalizedHeatmap();
            UpdateLocalizedRecentSessions();

            TopicProgressList.Clear();
            foreach (var tp in analytics.TopicProgress) TopicProgressList.Add(tp);

            if (_roadmapService != null)
            {
                ActiveRoadmap = await _roadmapService.SyncRoadmapProgressAsync(token)
                    ?? await _roadmapService.GetActiveRoadmapAsync(token);
            }

            var yearHeatmap = await _statsService.GetActivityHeatmapAsync(365, token);
            YearHeatmapList = yearHeatmap as IReadOnlyList<StudyHistoryDayDto> ?? yearHeatmap.ToList();

            if (_closedLoopService != null)
            {
                var atRiskResult = await _closedLoopService.GetAtRiskItemsAsync(30, token);
                AtRiskItems.Clear();
                if (atRiskResult.IsSuccess && atRiskResult.Value != null)
                {
                    foreach (var item in atRiskResult.Value)
                    {
                        AtRiskItems.Add(item);
                    }
                }
                AtRiskCount = AtRiskItems.Count;
            }

            if (_studyPlannerService != null)
            {
                TodayCurriculum = await _studyPlannerService.GetTodayCurriculumAsync(token);
                CurriculumTasks.Clear();
                if (TodayCurriculum?.Tasks != null)
                {
                    foreach (var t in TodayCurriculum.Tasks)
                    {
                        CurriculumTasks.Add(t);
                    }
                }
                HasCurriculumTasks = CurriculumTasks.Count > 0;
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on cancellation
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DashboardViewModel] LoadDashboardAsync error: {ex.Message}");
            LoadError = AppError.Create(
                ErrorCodes.DbConnectionFailed,
                Guid.NewGuid().ToString("N")[..8],
                new Dictionary<string, object?> { ["Detail"] = ex.Message });
        }
        finally
        {
            _isLoadingDashboard = false;
            IsLoading = false;
            if (LoadError == null)
            {
                _hasLoadedOnce = true;
            }
        }
    }

    [RelayCommand]
    public async Task SelectTimeBudgetAsync(string minutesText)
    {
        if (int.TryParse(minutesText, out int mins))
        {
            SelectedBudgetMinutes = mins;
            TimeBudgetPlan = await _advisorService.GetTimeBudgetPlanAsync(mins);
            UpdateTimeBudgetText();
        }
    }

    private void UpdateTimeBudgetText()
    {
        if (TimeBudgetPlan == null)
        {
            TimeBudgetSummaryText = string.Empty;
            return;
        }
        bool isVi = _localizationService.CurrentLanguage.StartsWith("vi", StringComparison.OrdinalIgnoreCase);
        TimeBudgetSummaryText = isVi ? TimeBudgetPlan.SummaryVi : TimeBudgetPlan.SummaryEn;
    }

    [RelayCommand]
    public void NavigateToRoadmap()
    {
        _navService.Navigate(typeof(RoadmapPage));
    }

    [RelayCommand]
    public async Task ContinueRoadmapAsync(CancellationToken cancellationToken = default)
    {
        if (IsSubmitting) return;
        if (ActiveRoadmap?.NextActiveNode == null || _roadmapService == null)
        {
            _navService.Navigate(typeof(RoadmapPage));
            return;
        }

        IsSubmitting = true;
        var targetNode = ActiveRoadmap.NextActiveNode;
        try
        {
            var context = await _roadmapService.GetNodeActionContextAsync(targetNode.Id, cancellationToken);

            switch (targetNode.Type)
            {
                case RoadmapNodeType.VocabularySet:
                    if (context?.TopicId != null && !string.IsNullOrWhiteSpace(context.TopicName))
                    {
                        var topicDto = new TopicDto(context.TopicId.Value, context.TopicName, null, null, null);
                        _navService.Navigate(typeof(ReviewPage), topicDto);
                    }
                    else if (context != null && context.LinkedWordIds.Count > 0)
                    {
                        _navService.Navigate(typeof(ReviewPage), context.LinkedWordIds);
                    }
                    else
                    {
                        _navService.Navigate(typeof(ReviewPage));
                    }
                    break;

                case RoadmapNodeType.GrammarPoint:
                    string grammarQuery = context?.GrammarQuery ?? targetNode.ReferenceName ?? targetNode.Title;
                    _navService.NavigateTo(HubRoutes.Grammar, GrammarSubTabs.Grammar, grammarQuery);
                    break;

                case RoadmapNodeType.MockTest:
                case RoadmapNodeType.Checkpoint:
                    if (context != null)
                    {
                        _navService.NavigateTo(HubRoutes.Practice, PracticeSubTabs.Test, context);
                    }
                    else
                    {
                        var fallbackExamType = ActiveRoadmap?.Target switch
                        {
                            ExamTarget.Toeic => ExamType.Toeic,
                            ExamTarget.Ielts => ExamType.Ielts,
                            ExamTarget.Vstep => ExamType.Vstep,
                            _ => (ExamType?)null
                        };
                        _navService.NavigateTo(HubRoutes.Practice, PracticeSubTabs.Test, new RoadmapNodeActionContextDto(
                            targetNode.Id,
                            targetNode.Title,
                            targetNode.Type,
                            targetNode.ReferenceId,
                            targetNode.ReferenceName,
                            Array.Empty<Guid>(),
                            targetNode.TargetItemCount,
                            targetNode.CompletedItemCount,
                            null,
                            null,
                            fallbackExamType));
                    }
                    break;

                default:
                    _navService.NavigateTo(HubRoutes.RoadmapSystem);
                    break;
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on cancellation
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DashboardViewModel] ContinueRoadmapAsync error: {ex.Message}");
            _navService.Navigate(typeof(RoadmapPage));
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    [RelayCommand]
    public void ExecuteAdviceAction()
    {
        if (DailyAdvice == null) return;
        switch (DailyAdvice.RecommendedAction)
        {
            case StudyAdviceActionType.UrgentReview:
                _navService.NavigateTo(HubRoutes.Review);
                break;
            case StudyAdviceActionType.WeakWordsQuiz:
                _navService.NavigateTo(HubRoutes.Practice, PracticeSubTabs.Test, true);
                break;
            case StudyAdviceActionType.MilestonePractice:
                _navService.NavigateTo(HubRoutes.Practice, PracticeSubTabs.Test);
                break;
            default:
                _navService.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Dictionary);
                break;
        }
    }

    [RelayCommand]
    public void StartReviewSession()
    {
        _navService.NavigateTo(HubRoutes.Review);
    }

    [RelayCommand]
    public void StartPracticeTest()
    {
        _navService.NavigateTo(HubRoutes.Practice, PracticeSubTabs.Test);
    }

    [RelayCommand]
    public void OpenVocabulary()
    {
        _navService.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Dictionary);
    }

    [RelayCommand]
    public void ReviewAtRiskWord(AtRiskItemDto? item)
    {
        if (item == null)
        {
            _navService.Navigate(typeof(ReviewPage));
            return;
        }
        _navService.Navigate(typeof(ReviewPage), new List<Guid> { item.WordId });
    }

    [RelayCommand]
    public async Task CompleteCurriculumTaskAsync(CurriculumTaskDto? task, CancellationToken cancellationToken = default)
    {
        if (task == null || _studyPlannerService == null || IsSubmitting) return;
        IsSubmitting = true;
        try
        {
            var updated = await _studyPlannerService.RecordTaskCompletionAsync(task.Type, 1, cancellationToken);
            TodayCurriculum = updated;
            CurriculumTasks.Clear();
            foreach (var t in updated.Tasks)
            {
                CurriculumTasks.Add(t);
            }
            HasCurriculumTasks = CurriculumTasks.Count > 0;
        }
        catch (OperationCanceledException)
        {
            // Expected on cancellation
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DashboardViewModel] CompleteCurriculumTaskAsync error: {ex.Message}");
        }
        finally
        {
            IsSubmitting = false;
        }
    }
}
