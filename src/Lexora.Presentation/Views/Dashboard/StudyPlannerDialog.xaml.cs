using System.ComponentModel;
using System.Runtime.CompilerServices;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Views.Dashboard;

public sealed partial class StudyPlannerDialog : ContentDialog, INotifyPropertyChanged
{
    private readonly IStudyPlannerService _plannerService;
    private readonly INavigationService? _navService;
    private readonly IToastNotificationService? _toastService;
    public ILocalizationService Loc { get; }

    private DailyCurriculumDto? _curriculum;
    private StudyGoalDto? _goal;

    public DailyCurriculumDto? Curriculum
    {
        get => _curriculum;
        set
        {
            _curriculum = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(OverallProgressText));
            OnPropertyChanged(nameof(DaysRemainingText));
            OnPropertyChanged(nameof(PacingBadgeText));
            OnPropertyChanged(nameof(MotivationalTip));
        }
    }

    public string OverallProgressText => Curriculum != null ? $"{Curriculum.OverallProgressPercent:F0}%" : "0%";
    public string DaysRemainingText => Curriculum != null ? string.Format(Loc.GetString("StudyPlanner_DaysRemaining"), Curriculum.DaysRemaining) : string.Empty;
    public string MotivationalTip => Loc.CurrentLanguage.StartsWith("vi")
        ? (Curriculum?.MotivationalTipVi ?? string.Empty)
        : (Curriculum?.MotivationalTipEn ?? string.Empty);

    public string PacingBadgeText => Curriculum?.PacingStatus switch
    {
        "Ahead" => Loc.GetString("StudyPlanner_PacingAhead"),
        "Behind" => Loc.GetString("StudyPlanner_PacingBehind"),
        _ => Loc.GetString("StudyPlanner_PacingOnTrack")
    };

    public StudyPlannerDialog(
        IStudyPlannerService plannerService,
        ILocalizationService loc,
        INavigationService? navService = null,
        IToastNotificationService? toastService = null)
    {
        _plannerService = plannerService;
        _navService = navService;
        Loc = loc;
        _toastService = toastService ?? App.Current.Services.GetService<IToastNotificationService>();
        this.InitializeComponent();

        Loaded += async (s, e) =>
        {
            await LoadPlannerDataAsync();
        };
    }

    private async Task LoadPlannerDataAsync()
    {
        _goal = await _plannerService.GetUserGoalAsync();
        Curriculum = await _plannerService.GetTodayCurriculumAsync();

        if (_goal != null)
        {
            TargetScoreBox.Text = _goal.TargetScore;
            TargetDatePicker.Date = new DateTimeOffset(_goal.TargetDate.ToDateTime(TimeOnly.MinValue));
            MinutesSlider.Value = _goal.DailyMinutesGoal;
            NewWordsSlider.Value = _goal.DailyNewWordsGoal;
            ReviewsSlider.Value = _goal.DailyReviewTarget;

            ExamTargetCombo.SelectedIndex = _goal.TargetExam switch
            {
                ExamType.Toeic => 0,
                ExamType.Ielts => 1,
                ExamType.Vstep => 2,
                _ => 3
            };
        }
    }

    private async void SaveGoal_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var targetDate = TargetDatePicker.Date.HasValue
                ? DateOnly.FromDateTime(TargetDatePicker.Date.Value.DateTime)
                : DateOnly.FromDateTime(DateTime.Today.AddMonths(3));

            var examType = ExamTargetCombo.SelectedIndex switch
            {
                0 => ExamType.Toeic,
                1 => ExamType.Ielts,
                2 => ExamType.Vstep,
                _ => ExamType.General
            };

            var goal = new StudyGoalDto(
                TargetExam: examType,
                TargetScore: string.IsNullOrWhiteSpace(TargetScoreBox.Text) ? "750+" : TargetScoreBox.Text.Trim(),
                TargetDate: targetDate,
                DailyMinutesGoal: (int)MinutesSlider.Value,
                DailyNewWordsGoal: (int)NewWordsSlider.Value,
                DailyReviewTarget: (int)ReviewsSlider.Value,
                IsConfigured: true
            );

            await _plannerService.SaveUserGoalAsync(goal);
            Curriculum = await _plannerService.GetTodayCurriculumAsync();

            GoalSavedInfoBar.Severity = InfoBarSeverity.Success;
            GoalSavedInfoBar.Message = Loc.GetString("StudyPlanner_GoalSaved");
            GoalSavedInfoBar.IsOpen = true;

            _toastService?.ShowSuccess(Loc.GetString("StudyPlanner_GoalSaved"));
        }
        catch (Exception ex)
        {
            GoalSavedInfoBar.Severity = InfoBarSeverity.Error;
            GoalSavedInfoBar.Message = ex.Message;
            GoalSavedInfoBar.IsOpen = true;

            _toastService?.ShowError(ex.Message);
        }
    }

    private void TaskNavigate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string navTag && _navService != null)
        {
            var task = btn.DataContext as CurriculumTaskDto;
            this.Hide();
            switch (navTag)
            {
                case "Review":
                    if (task?.Type == CurriculumTaskType.PracticeWeakWords)
                    {
                        _navService.Navigate(typeof(ReviewPage), Lexora.Application.DTOs.ReviewSessionMode.Difficult);
                    }
                    else if (task?.Type == CurriculumTaskType.LearnNewWords)
                    {
                        _navService.Navigate(typeof(ReviewPage), Lexora.Application.DTOs.ReviewSessionMode.LearnNew);
                    }
                    else
                    {
                        _navService.Navigate(typeof(ReviewPage));
                    }
                    break;
                case "Vocabulary":
                    _navService.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Dictionary);
                    break;
                case "Grammar":
                    if (!string.IsNullOrWhiteSpace(Curriculum?.RecommendedGrammarTitle))
                    {
                        _navService.NavigateTo(HubRoutes.Grammar, GrammarSubTabs.Grammar, Curriculum.RecommendedGrammarTitle);
                    }
                    else
                    {
                        _navService.NavigateTo(HubRoutes.Grammar, GrammarSubTabs.Grammar);
                    }
                    break;
                case "Test":
                    if (task?.Type == CurriculumTaskType.TakeAdaptiveQuiz)
                    {
                        _navService.NavigateTo(HubRoutes.Practice, PracticeSubTabs.Test, "Adaptive");
                    }
                    else
                    {
                        _navService.NavigateTo(HubRoutes.Practice, PracticeSubTabs.Test);
                    }
                    break;
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
