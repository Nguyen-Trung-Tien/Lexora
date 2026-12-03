using System.Collections.ObjectModel;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Views.LearningStorage;

public sealed partial class LearningStoragePage : Page, ILocalizableView, IThemeAwareView
{
    public LearningStorageViewModel ViewModel { get; }
    public Lexora.Presentation.Services.ILocalizationService Loc { get; }

    private readonly INavigationService _navigationService;
    private readonly IVocabularyService _vocabService;
    private readonly IGrammarService _grammarService;
    private readonly ILearningStorageService _storageService;
    private readonly ISmartSearchService _smartSearchService;
    private readonly IToastNotificationService? _toastService;
    private CancellationTokenSource? _searchCts;
    private readonly Action _noPracticeHandler;
    private readonly Action<string> _practiceFailedHandler;
    private readonly SizeChangedEventHandler _sizeChangedHandler;
    private readonly Windows.Foundation.TypedEventHandler<FrameworkElement, object> _themeChangedHandler;

    public LearningStoragePage()
    {
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        ViewModel = App.Current.Services.GetRequiredService<LearningStorageViewModel>();
        var scopeProvider = App.GetScopeProviderFor(ViewModel);
        Loc = App.Current.Services.GetRequiredService<Services.ILocalizationService>();
        _navigationService = App.Current.Services.GetRequiredService<INavigationService>();
        _vocabService = scopeProvider.GetRequiredService<IVocabularyService>();
        _grammarService = scopeProvider.GetRequiredService<IGrammarService>();
        _storageService = scopeProvider.GetRequiredService<ILearningStorageService>();
        _smartSearchService = App.Current.Services.GetRequiredService<ISmartSearchService>();
        _toastService = App.Current.Services.GetService<IToastNotificationService>();

        _noPracticeHandler = () => _toastService?.ShowWarning(Loc.GetString("Storage_Practice_NoQuestions"));
        _practiceFailedHandler = msg => _toastService?.ShowWarning(msg);
        _sizeChangedHandler = (s, e) => UpdateResponsiveLayout(e.NewSize.Width);
        _themeChangedHandler = (s, e) => OnThemeChanged();

        AttachPageHandlers();
        InitializeComponent();
        Unloaded += Page_Unloaded;
    }

    private void AttachPageHandlers()
    {
        ViewModel.NoPracticeQuestionsAvailable -= _noPracticeHandler;
        ViewModel.NoPracticeQuestionsAvailable += _noPracticeHandler;
        ViewModel.PracticeFailed -= _practiceFailedHandler;
        ViewModel.PracticeFailed += _practiceFailedHandler;
        SizeChanged -= _sizeChangedHandler;
        SizeChanged += _sizeChangedHandler;
        ActualThemeChanged -= _themeChangedHandler;
        ActualThemeChanged += _themeChangedHandler;
    }

    private void Page_Unloaded(object sender, RoutedEventArgs e)
    {
        ViewModel.NoPracticeQuestionsAvailable -= _noPracticeHandler;
        ViewModel.PracticeFailed -= _practiceFailedHandler;
        SizeChanged -= _sizeChangedHandler;
        ActualThemeChanged -= _themeChangedHandler;
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = null;
    }

    public void OnLanguageChanged()
    {
        void UpdateUI()
        {
            ViewModel.UpdateLanguageState();
            UpdateSegmentedButtons();
            UpdateSelectionModeUI();
            PopulateStatusFilterComboBox();
            if (StorageSearchBox != null)
            {
                StorageSearchBox.PlaceholderText = Loc.GetString("Storage_Search_Placeholder");
            }
            if (StorageListView != null)
            {
                var prevItems = StorageListView.ItemsSource;
                StorageListView.ItemsSource = null;
                StorageListView.ItemsSource = prevItems;
            }
            Bindings.Update();
        }

        if (DispatcherQueue.HasThreadAccess)
        {
            UpdateUI();
        }
        else
        {
            DispatcherQueue.TryEnqueue(UpdateUI);
        }
    }

    public void OnThemeChanged()
    {
        void UpdateThemeUI()
        {
            UpdateSegmentedButtons();
            UpdateSelectionModeUI();
            Bindings.Update();
        }

        if (DispatcherQueue.HasThreadAccess)
        {
            UpdateThemeUI();
        }
        else
        {
            DispatcherQueue.TryEnqueue(UpdateThemeUI);
        }
    }

    protected override async void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        OnLanguageChanged();
        OnThemeChanged();
        try
        {
            await ViewModel.InitializeAsync();
            UpdateSegmentedButtons();
            UpdateSelectionModeUI();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] OnNavigatedTo error: {ex.Message}");
        }
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        AttachPageHandlers();
        PopulateStatusFilterComboBox();
        UpdateSegmentedButtons();
        UpdateSelectionModeUI();
        UpdateResponsiveLayout(ActualWidth);
    }

    private void UpdateResponsiveLayout(double width)
    {
        if (StorageToolbarGrid == null || TabSwitcherBorder == null || StorageSearchBox == null || StorageActionsScrollViewer == null) return;

        if (width < 960)
        {
            if (StorageToolbarGrid.RowDefinitions.Count == 0)
            {
                StorageToolbarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                StorageToolbarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                StorageToolbarGrid.RowSpacing = 8;
            }

            Grid.SetRow(TabSwitcherBorder, 0);
            Grid.SetColumn(TabSwitcherBorder, 0);
            Grid.SetRow(StorageSearchBox, 0);
            Grid.SetColumn(StorageSearchBox, 1);
            Grid.SetColumnSpan(StorageSearchBox, 1);

            Grid.SetRow(StorageActionsScrollViewer, 1);
            Grid.SetColumn(StorageActionsScrollViewer, 0);
            Grid.SetColumnSpan(StorageActionsScrollViewer, 3);
        }
        else
        {
            if (StorageToolbarGrid.RowDefinitions.Count > 0)
            {
                StorageToolbarGrid.RowDefinitions.Clear();
                StorageToolbarGrid.RowSpacing = 0;
            }

            Grid.SetRow(TabSwitcherBorder, 0);
            Grid.SetColumn(TabSwitcherBorder, 0);
            Grid.SetRow(StorageSearchBox, 0);
            Grid.SetColumn(StorageSearchBox, 1);
            Grid.SetColumnSpan(StorageSearchBox, 1);

            Grid.SetRow(StorageActionsScrollViewer, 0);
            Grid.SetColumn(StorageActionsScrollViewer, 2);
            Grid.SetColumnSpan(StorageActionsScrollViewer, 1);
        }
    }
    private void StorageHelpButton_Click(object sender, RoutedEventArgs e)
    {
        StorageHelpTeachingTip.IsOpen = true;
    }

    private void OpenFullGuide_Click(object sender, RoutedEventArgs e)
    {
        StorageHelpTeachingTip.IsOpen = false;
        var tag = (sender as FrameworkElement)?.Tag?.ToString() ?? "Vocabulary";
        _navigationService.Navigate(typeof(HelpPage), tag);
    }
}

public partial class StorageCandidateItem : ObservableObject
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Badge { get; set; } = string.Empty;
    public string MatchReason { get; set; } = string.Empty;
    public bool HasMatchReason => !string.IsNullOrEmpty(MatchReason);
    public Visibility MatchReasonVisibility => HasMatchReason ? Visibility.Visible : Visibility.Collapsed;
    public bool IsRecommended { get; set; } = false;
    public double RelevanceScore { get; set; } = 0;

    [ObservableProperty]
    public partial bool IsSelected { get; set; } = false;

    [ObservableProperty]
    public partial bool IsAdding { get; set; } = false;

    public override string ToString() => string.IsNullOrWhiteSpace(Subtitle) ? Title : $"{Title} — {Subtitle}";
}
