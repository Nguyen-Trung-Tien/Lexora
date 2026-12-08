using Lexora.Application.DTOs.Common;
using Lexora.Application.Interfaces;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Lexora.Presentation.Views.Dashboard;
using Lexora.Presentation.Views.Grammar;
using Lexora.Presentation.Views.Help;
using Lexora.Presentation.Views.Homophones;
using Lexora.Presentation.Views.KnowledgeGraph;
using Lexora.Presentation.Views.LearningStorage;
using Lexora.Presentation.Views.Lexicon;
using Lexora.Presentation.Views.MemoryTips;
using Lexora.Presentation.Views.Phrases;
using Lexora.Presentation.Views.PracticeArena;
using Lexora.Presentation.Views.Review;
using Lexora.Presentation.Views.Roadmap;
using Lexora.Presentation.Views.Settings;
using Lexora.Presentation.Views.Test;
using Lexora.Presentation.Views.Vocabulary;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Views.Common;

public sealed partial class ShellPage : Page
{
    public ShellViewModel ViewModel { get; }
    private readonly INavigationService _navigationService;
    private readonly ILocalizationService _localizationService;
    private readonly IThemeService _themeService;
    private readonly IBackgroundTaskCoordinator? _taskCoordinator;
    private readonly IUserPreferencesService? _preferencesService;
    private readonly ShortcutManager? _shortcutManager;
    private readonly Dictionary<Type, bool> _pageThemeStates = new();
    private bool _isFocusModeActive;

    public ShellPage()
    {
        ViewModel = App.Current.Services.GetRequiredService<ShellViewModel>();
        _navigationService = App.Current.Services.GetRequiredService<INavigationService>();
        _localizationService = App.Current.Services.GetRequiredService<ILocalizationService>();
        _themeService = App.Current.Services.GetRequiredService<IThemeService>();
        _taskCoordinator = App.Current.Services.GetService<IBackgroundTaskCoordinator>();
        _preferencesService = App.Current.Services.GetService<IUserPreferencesService>();

        InitializeComponent();

        // Ensure navigation service is bound to ContentFrame immediately
        _navigationService.Initialize(ContentFrame);

        UpdateNavigationLabels();
        _localizationService.LanguageChanged += OnLanguageChanged;
        _themeService.ThemeChanged += OnThemeChanged;
        ActualThemeChanged += OnActualThemeChanged;

        if (_taskCoordinator != null)
        {
            _taskCoordinator.ProgressUpdated += OnBackgroundTaskProgressUpdated;
            GlobalProgressBanner.CancelRequested += (_, _) => _taskCoordinator.CancelActiveTask();
            if (_taskCoordinator.CurrentProgress != null)
            {
                GlobalProgressBanner.UpdateProgress(_taskCoordinator.CurrentProgress);
            }
        }

        if (App.Current.Services.GetService<IShortcutManager>() is ShortcutManager sm)
        {
            _shortcutManager = sm;
            sm.GlobalSearchRequested += OnGlobalSearchRequested;
            sm.ListeningLabRequested += OnListeningLabRequested;
        }

        Unloaded += (s, e) =>
        {
            _localizationService.LanguageChanged -= OnLanguageChanged;
            _themeService.ThemeChanged -= OnThemeChanged;
            ActualThemeChanged -= OnActualThemeChanged;
            if (_taskCoordinator != null)
            {
                _taskCoordinator.ProgressUpdated -= OnBackgroundTaskProgressUpdated;
            }
            if (_shortcutManager != null)
            {
                _shortcutManager.GlobalSearchRequested -= OnGlobalSearchRequested;
                _shortcutManager.ListeningLabRequested -= OnListeningLabRequested;
            }
            ViewModel.Dispose();
        };
    }

    private void OnBackgroundTaskProgressUpdated(object? sender, BackgroundTaskProgress? progress)
    {
        DispatcherQueue.TryEnqueue(() => GlobalProgressBanner.UpdateProgress(progress));
    }

    public void ToggleCommandPalette()
    {
        if (CommandPaletteOverlay.IsOpen)
        {
            CommandPaletteOverlay.Hide();
        }
        else
        {
            CommandPaletteOverlay.Show();
        }
    }

    public void SetFocusMode(bool enabled)
    {
        if (_isFocusModeActive == enabled) return;
        _isFocusModeActive = enabled;

        if (enabled)
        {
            NavView.IsPaneOpen = false;
            Motion.CompositionMotion.AnimateOpacity(NavView, 0.96f, Motion.MotionTokens.FocusMs);
        }
        else
        {
            Motion.CompositionMotion.AnimateOpacity(NavView, 1.0f, Motion.MotionTokens.FocusMs);
            if (_preferencesService != null && NavView.DisplayMode == NavigationViewDisplayMode.Expanded)
            {
                NavView.IsPaneOpen = _preferencesService.GetPreferences().IsNavPaneOpen;
            }
        }
    }

    private void OnListeningLabRequested(object? sender, EventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            CommandPaletteOverlay?.Hide();
            _navigationService.Navigate(typeof(PracticeArenaPage));
        });
    }

    private void OnGlobalSearchRequested(object? sender, EventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (CommandPaletteOverlay != null)
            {
                if (CommandPaletteOverlay.IsOpen)
                {
                    CommandPaletteOverlay.Hide();
                }
                else
                {
                    CommandPaletteOverlay.Show();
                }
            }
            else
            {
                GlobalSearchBox.Focus(FocusState.Programmatic);
            }
        });
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        void UpdateUI()
        {
            UpdateNavigationLabels();
            ViewModel.UpdateLocalizedTexts();
            CommandPaletteOverlay?.UpdateLocalizedTexts();
            Bindings.Update();
            if (ContentFrame.Content is ILocalizableView localizableView)
            {
                localizableView.OnLanguageChanged();
            }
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

    private bool _isNavInitialized;

    private async void NavView_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!_isNavInitialized)
            {
                _isNavInitialized = true;
                _navigationService.Initialize(ContentFrame);

                NavView.BackRequested += (s, args) =>
                {
                    if (_navigationService.CanGoBack)
                    {
                        _navigationService.GoBack();
                    }
                };

                NavView.PaneOpened += (s, args) => HandlePaneStateChanged();
                NavView.PaneClosed += (s, args) => HandlePaneStateChanged();

                ContentFrame.Navigated += (s, args) =>
                {
                    CommandPaletteOverlay?.Hide();
                    NavView.IsBackEnabled = _navigationService.CanGoBack;

                    if (ContentFrame.Content is IThemeAwareView navThemeAwareView)
                    {
                        navThemeAwareView.OnThemeChanged();
                    }

                    if (ContentFrame.Content is Page navPage)
                    {
                        Motion.CompositionMotion.AnimatePageEntrance(navPage);
                        bool isLight = ThemeResourceHelper.DetermineIsLight();
                        if (_pageThemeStates.TryGetValue(navPage.GetType(), out bool prevIsLight) && prevIsLight != isLight)
                        {
                            ThemeResourceHelper.RefreshVisualTreeItemsControls(navPage);
                        }
                        _pageThemeStates[navPage.GetType()] = isLight;
                    }

                    if (_navigationService.HasPendingNavigation)
                    {
                        return;
                    }

                    bool isFocusPage = ContentFrame.Content is ReviewPage or PracticeArenaPage or TestPage;
                    SetFocusMode(isFocusPage);

                    NavigationViewItem? targetItem = ContentFrame.Content switch
                    {
                        DashboardPage => NavItemCommandCenter,
                        LexiconWorkspacePage => NavItemLexicon,
                        VocabularyPage => NavItemLexicon,
                        HomophonesPage => NavItemLexicon,
                        KnowledgeGraphPage => NavItemLexicon,
                        LearningStoragePage => NavItemLexicon,
                        ReviewPage => NavItemReview,
                        PracticeArenaPage => NavItemPractice,
                        TestPage => NavItemPractice,
                        GrammarPage => NavItemGrammar,
                        PhrasesPage => NavItemGrammar,
                        MemoryTipsPage => NavItemGrammar,
                        RoadmapPage => NavItemRoadmapSystem,
                        SettingsPage => NavItemSettings,
                        HelpPage => NavItemSettings,
                        _ => null
                    };

                    if (targetItem != null && !ReferenceEquals(NavView.SelectedItem, targetItem))
                    {
                        NavView.SelectedItem = targetItem;
                    }
                };

                _navigationService.Navigate(typeof(DashboardPage));
            }

            UpdateNavigationLabels();
            await ViewModel.CheckDueReviewsAsync();

            _ = Task.Run(async () =>
            {
                await Task.Delay(2500);
                DispatcherQueue.TryEnqueue(async () =>
                {
                    await ViewModel.CheckForUpdatesAsync();
                });
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ShellPage] NavView_Loaded error: {ex.Message}");
        }
    }

    private void HandlePaneStateChanged()
    {
        if (ContentFrame.Content is FrameworkElement fe)
        {
            fe.InvalidateMeasure();
            fe.InvalidateArrange();
        }
    }

    private void NavView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer is NavigationViewItemHeader)
        {
            return;
        }

        if (args.IsSettingsInvoked || args.InvokedItemContainer == NavItemSettings)
        {
            if (_navigationService.CurrentPageType == typeof(SettingsPage))
            {
                return;
            }
            _navigationService.Navigate(typeof(SettingsPage));
            return;
        }

        var item = args.InvokedItemContainer as NavigationViewItem
            ?? sender.MenuItems.OfType<NavigationViewItem>()
                .Concat(sender.FooterMenuItems.OfType<NavigationViewItem>())
                .FirstOrDefault(i =>
                    Equals(i.Content, args.InvokedItem) ||
                    Equals(i.Tag, args.InvokedItem) ||
                    string.Equals(i.Content?.ToString(), args.InvokedItem?.ToString(), StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(i.Tag?.ToString(), args.InvokedItem?.ToString(), StringComparison.OrdinalIgnoreCase));

        if (item != null)
        {
            if (string.Equals(item.Tag?.ToString(), "ThemeToggle", StringComparison.OrdinalIgnoreCase))
            {
                _themeService.ToggleTheme();
                return;
            }

            NavigateToItem(item);
        }
    }

    private void NavigateToItem(NavigationViewItem item)
    {
        var tag = item.Tag?.ToString();
        var targetType = tag switch
        {
            "CommandCenter" or "Dashboard" => typeof(DashboardPage),
            "Lexicon" or "KnowledgeStudio" => typeof(LexiconWorkspacePage),
            "Review" => typeof(ReviewPage),
            "Practice" or "PracticeArena" => typeof(PracticeArenaPage),
            "Grammar" => typeof(GrammarPage),
            "RoadmapSystem" or "Roadmap" => typeof(RoadmapPage),
            "Vocabulary" => typeof(VocabularyPage),
            "Homophones" => typeof(HomophonesPage),
            "KnowledgeGraph" => typeof(KnowledgeGraphPage),
            "Test" => typeof(TestPage),
            "Phrases" => typeof(PhrasesPage),
            "MemoryTips" => typeof(MemoryTipsPage),
            "LearningStorage" => typeof(LearningStoragePage),
            "Settings" => typeof(SettingsPage),
            "Help" => typeof(HelpPage),
            _ => null
        };

        if (targetType != null)
        {
            if (_navigationService.CurrentPageType == targetType)
            {
                return;
            }
            _navigationService.Navigate(targetType);
        }
    }

    private void UpdateNavigationLabels()
    {
        NavItemCommandCenter.Content = _localizationService.GetString("Hub_CommandCenter");
        NavItemLexicon.Content = _localizationService.GetString("Hub_Lexicon");
        NavItemReview.Content = _localizationService.GetString("Hub_Review");
        NavItemPractice.Content = _localizationService.GetString("Hub_Practice");
        NavItemGrammar.Content = _localizationService.GetString("Hub_Grammar");
        NavItemRoadmapSystem.Content = _localizationService.GetString("Hub_RoadmapSystem");
        NavItemSettings.Content = _localizationService.GetString("Hub_Settings");
        GlobalSearchBox.PlaceholderText = _localizationService.GetString("Search_Placeholder");

        ToolTipService.SetToolTip(NavItemCommandCenter, _localizationService.GetString("Hub_CommandCenter_Tooltip"));
        ToolTipService.SetToolTip(NavItemLexicon, _localizationService.GetString("Hub_Lexicon_Tooltip"));
        ToolTipService.SetToolTip(NavItemReview, _localizationService.GetString("Hub_Review_Tooltip"));
        ToolTipService.SetToolTip(NavItemPractice, _localizationService.GetString("Hub_Practice_Tooltip"));
        ToolTipService.SetToolTip(NavItemGrammar, _localizationService.GetString("Hub_Grammar_Tooltip"));
        ToolTipService.SetToolTip(NavItemRoadmapSystem, _localizationService.GetString("Hub_RoadmapSystem_Tooltip"));
        ToolTipService.SetToolTip(NavItemSettings, _localizationService.GetString("Hub_Settings_Tooltip"));
        ToolTipService.SetToolTip(GlobalSearchBox, _localizationService.GetString("Shell_SearchTooltip"));
    }

    private void OnThemeChanged(object? sender, ElementTheme theme)
    {
        void UpdateThemeUI()
        {
            ThemeResourceHelper.RefreshLiveBrushes();
            if (ContentFrame != null)
            {
                ContentFrame.RequestedTheme = theme;
                if (ContentFrame.Content is IThemeAwareView themeAwareView)
                {
                    themeAwareView.OnThemeChanged();
                }
                if (ContentFrame.Content is DependencyObject contentDep)
                {
                    ThemeResourceHelper.RefreshVisualTreeItemsControls(contentDep);
                    if (ContentFrame.Content is Page p)
                    {
                        _pageThemeStates[p.GetType()] = ThemeResourceHelper.DetermineIsLight();
                    }
                }
            }
            if (SafeDialogExtensions.CurrentlyActiveDialog is DependencyObject activeDialog)
            {
                ThemeResourceHelper.RefreshVisualTreeItemsControls(activeDialog);
            }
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

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        void UpdateActualThemeUI()
        {
            ThemeResourceHelper.RefreshLiveBrushes();
            if (ContentFrame != null)
            {
                if (ContentFrame.Content is IThemeAwareView themeAwareView)
                {
                    themeAwareView.OnThemeChanged();
                }
                if (ContentFrame.Content is DependencyObject contentDep)
                {
                    ThemeResourceHelper.RefreshVisualTreeItemsControls(contentDep);
                    if (ContentFrame.Content is Page p)
                    {
                        _pageThemeStates[p.GetType()] = ThemeResourceHelper.DetermineIsLight();
                    }
                }
            }
            if (SafeDialogExtensions.CurrentlyActiveDialog is DependencyObject activeDialog)
            {
                ThemeResourceHelper.RefreshVisualTreeItemsControls(activeDialog);
            }
            Bindings.Update();
        }

        if (DispatcherQueue.HasThreadAccess)
        {
            UpdateActualThemeUI();
        }
        else
        {
            DispatcherQueue.TryEnqueue(UpdateActualThemeUI);
        }
    }

    private CancellationTokenSource? _searchCts;

    private async void GlobalSearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput)
            return;

        _searchCts?.Cancel();
        var cts = new CancellationTokenSource();
        _searchCts = cts;
        var ct = cts.Token;

        var query = sender.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(query))
        {
            sender.ItemsSource = null;
            return;
        }

        try
        {
            // Debounce delay to prevent flooding SQLite/EF Core on every keystroke
            await Task.Delay(250, ct);
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
        {
            return;
        }

        var suggestions = new List<SmartSearchSuggestion>();
        var lower = query.ToLowerInvariant();

        // 1. Quick Navigation Targets matching
        var navTargets = new[]
        {
            (Key: "dashboard", Page: "Dashboard", Title: _localizationService.GetString("Nav_Dashboard"), Subtitle: _localizationService.GetString("Search_SmartNav_Dashboard"), Glyph: "\uE80F"),
            (Key: "roadmap", Page: "Roadmap", Title: _localizationService.GetString("Nav_Roadmap"), Subtitle: _localizationService.GetString("Roadmap_Subtitle"), Glyph: "\uE81C"),
            (Key: "vocabulary", Page: "Vocabulary", Title: _localizationService.GetString("Nav_Vocabulary"), Subtitle: _localizationService.GetString("Search_SmartNav_Vocab"), Glyph: "\uE82D"),
            (Key: "homophones", Page: "Homophones", Title: _localizationService.GetString("Nav_Homophones"), Subtitle: _localizationService.GetString("Search_SmartNav_Homophones"), Glyph: "\uE768"),
            (Key: "knowledgegraph", Page: "KnowledgeGraph", Title: _localizationService.GetString("Nav_KnowledgeGraph"), Subtitle: _localizationService.GetString("KnowledgeGraph_Subtitle"), Glyph: "\uE81E"),
            (Key: "review", Page: "Review", Title: _localizationService.GetString("Nav_Review"), Subtitle: _localizationService.GetString("Search_SmartNav_Review"), Glyph: "\uE895"),
            (Key: "test", Page: "Test", Title: _localizationService.GetString("Nav_Test"), Subtitle: _localizationService.GetString("Search_SmartNav_Test"), Glyph: "\uE765"),
            (Key: "grammar", Page: "Grammar", Title: _localizationService.GetString("Nav_Grammar"), Subtitle: _localizationService.GetString("Search_SmartNav_Grammar"), Glyph: "\uE8D2"),
            (Key: "phrases", Page: "Phrases", Title: _localizationService.GetString("Nav_Phrases"), Subtitle: _localizationService.GetString("Phrases_Subtitle"), Glyph: "\uE8BD"),
            (Key: "memorytips", Page: "MemoryTips", Title: _localizationService.GetString("Nav_MemoryTips"), Subtitle: _localizationService.GetString("MemoryTips_Subtitle"), Glyph: "\uE8D7"),
            (Key: "storage", Page: "LearningStorage", Title: _localizationService.GetString("Nav_LearningStorage"), Subtitle: _localizationService.GetString("Search_SmartNav_LearningStorage"), Glyph: "\uE7B8"),
            (Key: "help", Page: "Help", Title: _localizationService.GetString("Nav_Help"), Subtitle: _localizationService.GetString("Help_Subtitle"), Glyph: "\uE9CE"),
            (Key: "settings", Page: "Settings", Title: _localizationService.GetString("Nav_Settings"), Subtitle: _localizationService.GetString("Search_SmartNav_Settings"), Glyph: "\uE713")
        };

        foreach (var nav in navTargets)
        {
            if (nav.Key.Contains(lower, StringComparison.OrdinalIgnoreCase) ||
                nav.Title.Contains(lower, StringComparison.OrdinalIgnoreCase) ||
                nav.Subtitle.Contains(lower, StringComparison.OrdinalIgnoreCase))
            {
                suggestions.Add(new SmartSearchSuggestion
                {
                    Title = nav.Title,
                    Subtitle = nav.Subtitle,
                    Glyph = nav.Glyph,
                    TargetPage = nav.Page
                });
            }
        }

        // 2. Vocabulary search matches (up to 8 words)
        try
        {
            using var scope = App.Current.Services.CreateScope();
            var vocabService = scope.ServiceProvider.GetRequiredService<Lexora.Application.Interfaces.IVocabularyService>();
            var matchingWords = await vocabService.SearchWordsAsync(query, pageSize: 8, cancellationToken: ct);

            if (ct.IsCancellationRequested) return;

            foreach (var word in matchingWords)
            {
                var posLabel = !string.IsNullOrWhiteSpace(word.PartsOfSpeechDisplay)
                    ? word.PartsOfSpeechDisplay
                    : LocalizationHelper.FormatPartOfSpeech(word.PrimaryPartOfSpeech);

                suggestions.Add(new SmartSearchSuggestion
                {
                    Title = word.Term,
                    Subtitle = string.IsNullOrWhiteSpace(word.PrimaryDefinition) ? posLabel : $"{posLabel} \u2022 {word.PrimaryDefinition}",
                    Glyph = "\uE8BD",
                    SearchTerm = word.Term,
                    TargetType = "Word"
                });
            }

            // 3. Grammar search matches (up to 4 rules)
            var grammarService = scope.ServiceProvider.GetRequiredService<Lexora.Application.Interfaces.IGrammarService>();
            var matchingRules = await grammarService.SearchRulesAsync(query, cancellationToken: ct);

            if (ct.IsCancellationRequested) return;

            var prefix = _localizationService.GetString("Search_GrammarRule_Prefix");
            foreach (var rule in matchingRules.Take(4))
            {
                var sub = !string.IsNullOrWhiteSpace(rule.Structure)
                    ? $"{prefix} \u2022 {rule.Structure}"
                    : (!string.IsNullOrWhiteSpace(rule.ExplanationVi) ? $"{prefix} \u2022 {rule.ExplanationVi}" : prefix);

                suggestions.Add(new SmartSearchSuggestion
                {
                    Title = rule.Title,
                    Subtitle = sub,
                    Glyph = "\uE8D2",
                    SearchTerm = rule.Title,
                    TargetType = "Grammar"
                });
            }

            // 4. Closest suggestions fallback if no direct matches found
            if (suggestions.Count == 0 && query.Length >= 2)
            {
                var smartWords = await vocabService.SmartSearchWordsAsync(search: query, pageSize: 1, cancellationToken: ct);
                var closestLabel = _localizationService.GetString("Search_ClosestSuggestions");
                foreach (var s in smartWords.ClosestSuggestions.Take(3))
                {
                    suggestions.Add(new SmartSearchSuggestion
                    {
                        Title = s,
                        Subtitle = closestLabel,
                        Glyph = "\uE721",
                        SearchTerm = s,
                        TargetType = "Word"
                    });
                }

                if (suggestions.Count == 0)
                {
                    var smartGrammar = await grammarService.SmartSearchRulesAsync(search: query, pageSize: 1, cancellationToken: ct);
                    foreach (var s in smartGrammar.ClosestSuggestions.Take(3))
                    {
                        suggestions.Add(new SmartSearchSuggestion
                        {
                            Title = s,
                            Subtitle = $"{closestLabel} \u2022 {prefix}",
                            Glyph = "\uE8D2",
                            SearchTerm = s,
                            TargetType = "Grammar"
                        });
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch
        {
            // Suppress search preview errors
        }

        if (!ct.IsCancellationRequested)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!ct.IsCancellationRequested)
                {
                    sender.ItemsSource = suggestions;
                }
            });
        }
    }

    private void GlobalSearchBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is SmartSearchSuggestion item)
        {
            sender.Text = item.SearchTerm ?? item.Title;
        }
    }

    private void GlobalSearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        if (args.ChosenSuggestion is SmartSearchSuggestion chosen)
        {
            if (!string.IsNullOrEmpty(chosen.TargetPage))
            {
                switch (chosen.TargetPage)
                {
                    case "Dashboard":
                        _navigationService.Navigate(typeof(DashboardPage));
                        NavView.SelectedItem = NavItemCommandCenter;
                        break;
                    case "Roadmap":
                        _navigationService.Navigate(typeof(RoadmapPage));
                        NavView.SelectedItem = NavItemRoadmapSystem;
                        break;
                    case "KnowledgeGraph":
                        _navigationService.Navigate(typeof(LexiconWorkspacePage), "KnowledgeGraph");
                        NavView.SelectedItem = NavItemLexicon;
                        break;
                    case "Help":
                        _navigationService.Navigate(typeof(HelpPage));
                        NavView.SelectedItem = NavItemSettings;
                        break;
                    case "Vocabulary":
                        _navigationService.Navigate(typeof(LexiconWorkspacePage), "Dictionary");
                        NavView.SelectedItem = NavItemLexicon;
                        break;
                    case "Homophones":
                        _navigationService.Navigate(typeof(LexiconWorkspacePage), "Homophones");
                        NavView.SelectedItem = NavItemLexicon;
                        break;
                    case "Review":
                        _navigationService.Navigate(typeof(ReviewPage));
                        NavView.SelectedItem = NavItemReview;
                        break;
                    case "Test":
                        _navigationService.Navigate(typeof(PracticeArenaPage), "Test");
                        NavView.SelectedItem = NavItemPractice;
                        break;
                    case "Grammar":
                        _navigationService.Navigate(typeof(GrammarPage));
                        NavView.SelectedItem = NavItemGrammar;
                        break;
                    case "Phrases":
                        _navigationService.Navigate(typeof(PhrasesPage));
                        NavView.SelectedItem = NavItemGrammar;
                        break;
                    case "MemoryTips":
                        _navigationService.Navigate(typeof(MemoryTipsPage));
                        NavView.SelectedItem = NavItemGrammar;
                        break;
                    case "LearningStorage":
                        _navigationService.Navigate(typeof(LearningStoragePage));
                        NavView.SelectedItem = NavItemLexicon;
                        break;
                    case "Settings":
                        _navigationService.Navigate(typeof(SettingsPage));
                        NavView.SelectedItem = NavItemSettings;
                        break;
                }
                return;
            }

            if (chosen.TargetType == "Homophone")
            {
                _navigationService.Navigate(typeof(HomophonesPage), chosen.SearchTerm ?? chosen.Title);
                NavView.SelectedItem = NavItemLexicon;
                return;
            }

            if (chosen.TargetType == "Grammar")
            {
                _navigationService.Navigate(typeof(GrammarPage), chosen.SearchTerm ?? chosen.Title);
                NavView.SelectedItem = NavItemGrammar;
                return;
            }

            if (!string.IsNullOrEmpty(chosen.SearchTerm))
            {
                _navigationService.Navigate(typeof(VocabularyPage), chosen.SearchTerm);
                NavView.SelectedItem = NavItemLexicon;
                return;
            }
        }

        var query = args.QueryText?.Trim();
        if (!string.IsNullOrEmpty(query))
        {
            _navigationService.Navigate(typeof(VocabularyPage), query);
            NavView.SelectedItem = NavItemLexicon;
        }
    }

    private void ReviewNowButton_Click(object sender, RoutedEventArgs e)
    {
        _navigationService.Navigate(typeof(ReviewPage));
        NavView.SelectedItem = NavItemReview;
    }
}
