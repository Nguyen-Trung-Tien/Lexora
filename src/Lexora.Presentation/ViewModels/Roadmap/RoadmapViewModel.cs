using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.Views;

namespace Lexora.Presentation.ViewModels;

public partial class RoadmapViewModel : ObservableObject, IDisposable
{
    private readonly IRoadmapService _roadmapService;
    private readonly INavigationService _navService;
    private readonly ILocalizationService _localizationService;
    private readonly IUserPreferencesService _preferencesService;
    private readonly EventHandler? _languageChangedHandler;
    private readonly SemaphoreSlim _actionLock = new(1, 1);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NextActiveNode))]
    [NotifyPropertyChangedFor(nameof(HasNextActiveNode))]
    [NotifyPropertyChangedFor(nameof(HasActiveRoadmap))]
    [NotifyPropertyChangedFor(nameof(Milestones))]
    [NotifyPropertyChangedFor(nameof(DailyPaceItemsDisplay))]
    [NotifyPropertyChangedFor(nameof(DailyPaceStatusDisplay))]
    public partial StudyRoadmapDto? ActiveRoadmap { get; set; }

    public bool HasActiveRoadmap => ActiveRoadmap != null;

    public IReadOnlyList<MilestoneDto> Milestones => ActiveRoadmap?.Milestones ?? Array.Empty<MilestoneDto>();

    public ObservableCollection<StudyRoadmapDto> AllRoadmaps { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTrackView))]
    [NotifyPropertyChangedFor(nameof(IsMapView))]
    [NotifyPropertyChangedFor(nameof(IsManageView))]
    public partial int SelectedViewMode { get; set; } = 0;

    public bool IsTrackView => SelectedViewMode == 0;
    public bool IsMapView => SelectedViewMode == 0; // Compatibility alias
    public bool IsManageView => SelectedViewMode == 1;

    partial void OnSelectedViewModeChanged(int value)
    {
        try
        {
            var prefs = _preferencesService.GetPreferences();
            if (prefs.RoadmapViewMode != value)
            {
                _ = _preferencesService.SavePreferencesAsync(prefs with { RoadmapViewMode = value });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[RoadmapViewModel] Failed to save view mode preference: {ex.Message}");
        }
    }

    [ObservableProperty]
    public partial double CanvasZoom { get; set; } = 1.0;

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAdvanceProgress))]
    [NotifyPropertyChangedFor(nameof(CanMarkSelectedNodeCompleted))]
    public partial bool IsSubmittingAction { get; set; }

    public bool CanAdvanceProgress => !IsSubmittingAction && SelectedNode != null && SelectedNode.CanStartPractice;
    public bool CanMarkSelectedNodeCompleted => !IsSubmittingAction && SelectedNode != null && SelectedNode.Status != NodeStatus.Locked && SelectedNode.Status != NodeStatus.Mastered;

    public RoadmapNodeDto? NextActiveNode => ActiveRoadmap?.NextActiveNode;
    public bool HasNextActiveNode => NextActiveNode != null;

    public string DailyPaceItemsDisplay => ActiveRoadmap == null
        ? string.Empty
        : string.Format(_localizationService.GetString("Roadmap_ItemsPerDay"), ActiveRoadmap.RecommendedDailyItems);

    public string DailyPaceStatusDisplay => ActiveRoadmap == null
        ? string.Empty
        : _localizationService.GetString(ActiveRoadmap.PacingStatusKey);

    public string SelectedNodeTypeDisplay => SelectedNode == null
        ? string.Empty
        : _localizationService.GetString(SelectedNode.TypeLocalizationKey);

    public string SelectedNodeStatusDisplay => SelectedNode == null
        ? string.Empty
        : _localizationService.GetString(SelectedNode.StatusLocalizationKey);

    [ObservableProperty]
    public partial ExamTarget SelectedExamTarget { get; set; } = ExamTarget.Toeic;

    [ObservableProperty]
    public partial double StartingScore { get; set; } = 450;

    [ObservableProperty]
    public partial double TargetScore { get; set; } = 750;

    [ObservableProperty]
    public partial int DurationWeeks { get; set; } = 12;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAdvanceProgress))]
    [NotifyPropertyChangedFor(nameof(CanMarkSelectedNodeCompleted))]
    [NotifyPropertyChangedFor(nameof(SelectedNodeLinkedTopicDisplay))]
    [NotifyPropertyChangedFor(nameof(SelectedNodeTypeDisplay))]
    [NotifyPropertyChangedFor(nameof(SelectedNodeStatusDisplay))]
    public partial RoadmapNodeDto? SelectedNode { get; set; }

    public string SelectedNodeLinkedTopicDisplay => SelectedNode?.ReferenceDisplay ?? string.Empty;

    [ObservableProperty]
    public partial bool IsNodeDetailOpen { get; set; } = true;

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    public ObservableCollection<RoadmapNodeDto> VisualNodes { get; } = new();

    public ILocalizationService Loc => _localizationService;

    public IReadOnlyList<ExamTarget> ExamTargets { get; } = (ExamTarget[])
    [
        ExamTarget.Toeic,
        ExamTarget.Ielts,
        ExamTarget.Vstep
    ];

    public RoadmapViewModel(
        IRoadmapService roadmapService,
        INavigationService navService,
        ILocalizationService localizationService,
        IUserPreferencesService preferencesService)
    {
        _roadmapService = roadmapService ?? throw new ArgumentNullException(nameof(roadmapService));
        _navService = navService ?? throw new ArgumentNullException(nameof(navService));
        _localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
        _preferencesService = preferencesService ?? throw new ArgumentNullException(nameof(preferencesService));

        _languageChangedHandler = (s, e) =>
        {
            OnPropertyChanged(nameof(Loc));
            OnPropertyChanged(nameof(DailyPaceItemsDisplay));
            OnPropertyChanged(nameof(DailyPaceStatusDisplay));
            OnPropertyChanged(nameof(SelectedNodeTypeDisplay));
            OnPropertyChanged(nameof(SelectedNodeStatusDisplay));
        };
        _localizationService.LanguageChanged += _languageChangedHandler;

        // Restore saved view mode preference
        var prefs = _preferencesService.GetPreferences();
        SelectedViewMode = (prefs.RoadmapViewMode >= 0 && prefs.RoadmapViewMode <= 1) ? prefs.RoadmapViewMode : 0;
    }

    [RelayCommand]
    public void SetViewMode(int mode)
    {
        if (mode >= 0 && mode <= 1)
        {
            SelectedViewMode = mode;
        }
    }

    [RelayCommand]
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await LoadActiveRoadmapAsync(cancellationToken);
    }

    [RelayCommand]
    public async Task LoadActiveRoadmapAsync(CancellationToken cancellationToken = default)
    {
        await _actionLock.WaitAsync(cancellationToken);
        try
        {
            await LoadActiveRoadmapCoreAsync(cancellationToken);
        }
        finally
        {
            _actionLock.Release();
        }
    }

    private async Task LoadActiveRoadmapCoreAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Only show full loading spinner if we don't have an active roadmap yet
            if (ActiveRoadmap == null)
            {
                IsLoading = true;
            }
            StatusMessage = string.Empty;

            // 1. Synchronize real progress from learning logs and words first
            var syncedRoadmap = await _roadmapService.SyncRoadmapProgressAsync(cancellationToken);
            ActiveRoadmap = syncedRoadmap ?? await _roadmapService.GetActiveRoadmapAsync(cancellationToken);

            // 2. Cache visual nodes for backwards compatibility
            var newNodes = new List<RoadmapNodeDto>();
            if (ActiveRoadmap != null)
            {
                foreach (var milestone in ActiveRoadmap.Milestones)
                {
                    foreach (var node in milestone.Nodes)
                    {
                        newNodes.Add(node);
                    }
                }

                // Default selection to next active node or first node
                if (SelectedNode == null || !newNodes.Any(n => n.Id == SelectedNode.Id))
                {
                    SelectedNode = ActiveRoadmap.NextActiveNode ?? newNodes.FirstOrDefault();
                }
                else
                {
                    SelectedNode = newNodes.FirstOrDefault(n => n.Id == SelectedNode.Id) ?? SelectedNode;
                }

                if (SelectedNode != null)
                {
                    IsNodeDetailOpen = true;
                }

                // Persist active roadmap id
                var prefs = _preferencesService.GetPreferences();
                if (prefs.LastActiveRoadmapId != ActiveRoadmap.Id)
                {
                    _ = _preferencesService.SavePreferencesAsync(prefs with { LastActiveRoadmapId = ActiveRoadmap.Id });
                }
            }

            VisualNodes.Clear();
            foreach (var node in newNodes)
            {
                VisualNodes.Add(node);
            }

            OnPropertyChanged(nameof(VisualNodes));
            OnPropertyChanged(nameof(NextActiveNode));
            OnPropertyChanged(nameof(HasNextActiveNode));
            OnPropertyChanged(nameof(Milestones));

            // 3. Load all roadmaps for switcher
            var all = await _roadmapService.GetAllRoadmapsAsync(cancellationToken);
            AllRoadmaps.Clear();
            foreach (var r in all)
            {
                AllRoadmaps.Add(r);
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            System.Diagnostics.Debug.WriteLine($"[RoadmapViewModel] LoadActiveRoadmapCoreAsync error: {ex}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    public async Task SyncProgressAsync()
    {
        await _actionLock.WaitAsync();
        try
        {
            StatusMessage = string.Empty;
            var updated = await _roadmapService.SyncRoadmapProgressAsync();
            if (updated != null)
            {
                ActiveRoadmap = updated;
                var newNodes = new List<RoadmapNodeDto>();
                foreach (var milestone in ActiveRoadmap.Milestones)
                {
                    foreach (var node in milestone.Nodes)
                    {
                        newNodes.Add(node);
                    }
                }

                VisualNodes.Clear();
                foreach (var node in newNodes)
                {
                    VisualNodes.Add(node);
                }

                OnPropertyChanged(nameof(VisualNodes));
                OnPropertyChanged(nameof(NextActiveNode));
                OnPropertyChanged(nameof(HasNextActiveNode));
                OnPropertyChanged(nameof(Milestones));

                if (SelectedNode != null)
                {
                    SelectedNode = newNodes.FirstOrDefault(n => n.Id == SelectedNode.Id) ?? SelectedNode;
                }
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            System.Diagnostics.Debug.WriteLine($"[RoadmapViewModel] SyncProgressAsync error: {ex}");
        }
        finally
        {
            _actionLock.Release();
        }
    }

    [RelayCommand]
    public void ZoomIn() => CanvasZoom = Math.Min(1.4, Math.Round(CanvasZoom + 0.15, 2));

    [RelayCommand]
    public void ZoomOut() => CanvasZoom = Math.Max(0.65, Math.Round(CanvasZoom - 0.15, 2));

    [RelayCommand]
    public void ResetZoom() => CanvasZoom = 1.0;

    [RelayCommand]
    public void SelectNode(RoadmapNodeDto node)
    {
        SelectedNode = node;
        IsNodeDetailOpen = node != null;
        OnPropertyChanged(nameof(CanAdvanceProgress));
        OnPropertyChanged(nameof(SelectedNodeLinkedTopicDisplay));
    }

    [RelayCommand]
    public void CloseNodeDetail()
    {
        IsNodeDetailOpen = false;
        OnPropertyChanged(nameof(CanAdvanceProgress));
    }

    [RelayCommand]
    public async Task StartLearningNodeAsync(RoadmapNodeDto? node)
    {
        var target = node ?? SelectedNode ?? NextActiveNode;
        if (target == null || target.Status == NodeStatus.Locked) return;

        try
        {
            var context = await _roadmapService.GetNodeActionContextAsync(target.Id);

            switch (target.Type)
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
                    string grammarQuery = context?.GrammarQuery ?? target.ReferenceName ?? target.Title;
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
                            target.Id,
                            target.Title,
                            target.Type,
                            target.ReferenceId,
                            target.ReferenceName,
                            Array.Empty<Guid>(),
                            target.TargetItemCount,
                            target.CompletedItemCount,
                            null,
                            null,
                            fallbackExamType));
                    }
                    break;

                default:
                    _navService.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Dictionary);
                    break;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    public async Task ViewInVocabularyAsync(RoadmapNodeDto? node)
    {
        var target = node ?? SelectedNode;
        if (target == null) return;

        var context = await _roadmapService.GetNodeActionContextAsync(target.Id);
        string query = context?.TopicName ?? target.ReferenceName ?? target.Title;
        _navService.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Dictionary, query);
    }

    [RelayCommand]
    public async Task MarkNodeCompletedAsync(RoadmapNodeDto? node)
    {
        var target = node ?? SelectedNode;
        if (target == null || target.Status == NodeStatus.Locked || !_actionLock.Wait(0)) return;

        try
        {
            IsSubmittingAction = true;
            int remaining = Math.Max(1, target.TargetItemCount - target.CompletedItemCount);
            await _roadmapService.UpdateNodeProgressAsync(target.Id, remaining, 2.8);
            await LoadActiveRoadmapCoreAsync();

            if (SelectedNode != null)
            {
                SelectedNode = VisualNodes.FirstOrDefault(n => n.Id == target.Id) ?? SelectedNode;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsSubmittingAction = false;
            _actionLock.Release();
            OnPropertyChanged(nameof(CanAdvanceProgress));
            OnPropertyChanged(nameof(CanMarkSelectedNodeCompleted));
        }
    }

    [RelayCommand]
    public void NavigateToModule(RoadmapNodeDto? node)
    {
        var target = node ?? SelectedNode;
        if (target == null) return;

        _ = StartLearningNodeAsync(target);
    }

    public void Dispose()
    {
        if (_languageChangedHandler != null)
        {
            _localizationService.LanguageChanged -= _languageChangedHandler;
        }
        _actionLock.Dispose();
        GC.SuppressFinalize(this);
    }
}
