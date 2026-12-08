using System.Collections.ObjectModel;
using Lexora.Application.DTOs.Search;
using Lexora.Application.Interfaces.Search;
using Lexora.Presentation.Services;
using Lexora.Presentation.Views.Dashboard;
using Lexora.Presentation.Views.Grammar;
using Lexora.Presentation.Views.Help;
using Lexora.Presentation.Views.Lexicon;
using Lexora.Presentation.Views.PracticeArena;
using Lexora.Presentation.Views.Review;
using Lexora.Presentation.Views.Roadmap;
using Lexora.Presentation.Views.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Lexora.Presentation.Controls.Shared;

public sealed class CommandPaletteEntry
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public string Glyph { get; init; } = "\uE721";
    public string CategoryLabel { get; init; } = string.Empty;
    public string RouteOrActionId { get; init; } = string.Empty;
    public CommandSearchCategory Category { get; init; }
    public bool HasSubtitle => !string.IsNullOrWhiteSpace(Subtitle);
}

public sealed partial class CommandPaletteDialog : UserControl
{
    private readonly ObservableCollection<CommandPaletteEntry> _items = new();
    private CancellationTokenSource? _searchCts;

    public bool IsOpen => Visibility == Visibility.Visible;

    public CommandPaletteDialog()
    {
        InitializeComponent();
        ResultsListView.ItemsSource = _items;
        Loaded += (_, _) => UpdateLocalizedTexts();
    }

    public void UpdateLocalizedTexts()
    {
        var loc = App.Current?.Services?.GetService<ILocalizationService>();
        if (loc == null) return;

        SearchBox.PlaceholderText = loc.GetString("TitleBar_CommandPaletteHint");
        FooterHintText.Text = loc.GetString("Palette_FooterHint");
        NoResultsText.Text = loc.GetString("Palette_NoResults");
    }

    public void Show()
    {
        RequestedTheme = Helpers.DialogHelper.ResolveActualTheme(XamlRoot);
        UpdateLocalizedTexts();
        SearchErrorBar.IsOpen = false;
        Visibility = Visibility.Visible;

        if (App.Current.Services.GetService<IShortcutManager>() is { } sm)
        {
            sm.IsOverlayOpen = true;
        }

        SearchBox.Text = string.Empty;
        _ = ExecuteSearchAsync(string.Empty);

        DispatcherQueue.TryEnqueue(() =>
        {
            SearchBox.Focus(FocusState.Programmatic);
        });
    }

    public void Hide()
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = null;
        Visibility = Visibility.Collapsed;

        if (App.Current.Services.GetService<IShortcutManager>() is { } sm)
        {
            sm.IsOverlayOpen = false;
        }
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        await ExecuteSearchAsync(SearchBox.Text);
    }

    private async Task ExecuteSearchAsync(string query)
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = new CancellationTokenSource();
        var ct = _searchCts.Token;

        try
        {
            // 150ms debounce per spec (06-page-by-page-blueprint)
            if (!string.IsNullOrWhiteSpace(query))
            {
                LoadingSkeletonPanel.Visibility = Visibility.Visible;
                NoResultsPanel.Visibility = Visibility.Collapsed;
                await Task.Delay(150, ct);
            }

            using var scope = App.Current.Services.CreateScope();
            var searchService = scope.ServiceProvider.GetRequiredService<ICommandSearchService>();
            var loc = scope.ServiceProvider.GetRequiredService<ILocalizationService>();
            var errorLocalizer = scope.ServiceProvider.GetRequiredService<IErrorMessageLocalizer>();

            var result = await searchService.SearchAsync(query, maxResults: 25, ct);
            if (ct.IsCancellationRequested) return;

            LoadingSkeletonPanel.Visibility = Visibility.Collapsed;

            if (result.IsFailure)
            {
                SearchErrorBar.Message = errorLocalizer.GetLocalizedMessage(result.Error);
                SearchErrorBar.IsOpen = true;
                return;
            }

            SearchErrorBar.IsOpen = false;
            _items.Clear();

            foreach (var dto in result.Value)
            {
                var localizedTitle = !string.IsNullOrWhiteSpace(dto.LocalizationKey)
                    ? loc.GetString(dto.LocalizationKey)
                    : dto.Title;

                _items.Add(new CommandPaletteEntry
                {
                    Id = dto.Id,
                    Title = localizedTitle,
                    Subtitle = dto.Subtitle ?? string.Empty,
                    Glyph = ResolveGlyph(dto.Category),
                    CategoryLabel = ResolveCategoryLabel(dto.Category, loc),
                    RouteOrActionId = dto.RouteOrActionId,
                    Category = dto.Category
                });
            }

            NoResultsPanel.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_items.Count > 0)
            {
                ResultsListView.SelectedIndex = 0;
            }
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer query
        }
        catch (Exception ex)
        {
            LoadingSkeletonPanel.Visibility = Visibility.Collapsed;
            SearchErrorBar.Message = ex.Message;
            SearchErrorBar.IsOpen = true;
        }
    }

    private static string ResolveGlyph(CommandSearchCategory category) => category switch
    {
        CommandSearchCategory.Vocabulary => "\uE82D",
        CommandSearchCategory.Grammar => "\uE8A5",
        CommandSearchCategory.Phrase => "\uE8BD",
        CommandSearchCategory.Navigation => "\uE80F",
        CommandSearchCategory.Action => "\uE945",
        _ => "\uE721"
    };

    private static string ResolveCategoryLabel(CommandSearchCategory category, ILocalizationService loc) => category switch
    {
        CommandSearchCategory.Vocabulary => loc.GetString("Palette_Category_Vocabulary"),
        CommandSearchCategory.Grammar => loc.GetString("Palette_Category_Grammar"),
        CommandSearchCategory.Phrase => loc.GetString("Palette_Category_Phrase"),
        CommandSearchCategory.Navigation => loc.GetString("Palette_Category_Navigation"),
        CommandSearchCategory.Action => loc.GetString("Palette_Category_Action"),
        _ => string.Empty
    };

    private void SearchBox_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        HandleNavigationKey(e);
    }

    private void ResultsListView_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        HandleNavigationKey(e);
    }

    private void HandleNavigationKey(KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape)
        {
            Hide();
            e.Handled = true;
            return;
        }

        if (_items.Count == 0) return;

        if (e.Key == VirtualKey.Down)
        {
            var next = Math.Min(_items.Count - 1, ResultsListView.SelectedIndex + 1);
            ResultsListView.SelectedIndex = next;
            ResultsListView.ScrollIntoView(_items[next]);
            e.Handled = true;
        }
        else if (e.Key == VirtualKey.Up)
        {
            var prev = Math.Max(0, ResultsListView.SelectedIndex - 1);
            ResultsListView.SelectedIndex = prev;
            ResultsListView.ScrollIntoView(_items[prev]);
            e.Handled = true;
        }
        else if (e.Key == VirtualKey.Enter)
        {
            if (ResultsListView.SelectedItem is CommandPaletteEntry selected)
            {
                ExecuteEntry(selected);
                e.Handled = true;
            }
        }
    }

    private void ResultsListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is CommandPaletteEntry entry)
        {
            ExecuteEntry(entry);
        }
    }

    private void ExecuteEntry(CommandPaletteEntry entry)
    {
        Hide();

        var nav = App.Current.Services.GetService<INavigationService>();
        if (nav == null) return;

        var route = entry.RouteOrActionId;
        if (string.Equals(route, "Action_ToggleTheme", StringComparison.OrdinalIgnoreCase))
        {
            App.Current.Services.GetService<IThemeService>()?.ToggleTheme();
            return;
        }
        if (string.Equals(route, "Action_SmartImport", StringComparison.OrdinalIgnoreCase))
        {
            nav.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Dictionary);
            return;
        }
        if (string.Equals(route, "Action_CreateBackup", StringComparison.OrdinalIgnoreCase)
            || string.Equals(route, "Action_CheckUpdates", StringComparison.OrdinalIgnoreCase))
        {
            nav.NavigateTo(HubRoutes.Settings);
            return;
        }

        if (route.Contains("Dashboard", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.CommandCenter);
        else if (route.Contains("Topics", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Topics);
        else if (route.Contains("Homophone", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Homophones);
        else if (route.Contains("KnowledgeGraph", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.KnowledgeGraph);
        else if (route.Contains("Storage", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.LearningStorage);
        else if (route.Contains("KnowledgeStudio", StringComparison.OrdinalIgnoreCase) || route.Contains("Vocabulary", StringComparison.OrdinalIgnoreCase) || route.Contains("Lexicon", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Dictionary);
        else if (route.Contains("Review", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Review);
        else if (route.Contains("Practice", StringComparison.OrdinalIgnoreCase) || route.Contains("Test", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Practice, PracticeSubTabs.Test);
        else if (route.Contains("Phrases", StringComparison.OrdinalIgnoreCase) || route.StartsWith("phrase:", StringComparison.OrdinalIgnoreCase) || entry.Category == CommandSearchCategory.Phrase) nav.NavigateTo(HubRoutes.Grammar, GrammarSubTabs.Phrases);
        else if (route.Contains("MemoryTips", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Grammar, GrammarSubTabs.MemoryTips);
        else if (route.Contains("Grammar", StringComparison.OrdinalIgnoreCase) || entry.Category == CommandSearchCategory.Grammar) nav.NavigateTo(HubRoutes.Grammar, GrammarSubTabs.Grammar);
        else if (route.Contains("Roadmap", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.RoadmapSystem);
        else if (route.Contains("Help", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Help);
        else if (route.Contains("Settings", StringComparison.OrdinalIgnoreCase)) nav.NavigateTo(HubRoutes.Settings);
        else if (entry.Category == CommandSearchCategory.Vocabulary) nav.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Dictionary, entry.Title);
    }

    private void RootOverlay_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, RootOverlay))
        {
            Hide();
        }
    }

    private void PaletteCard_Tapped(object sender, TappedRoutedEventArgs e)
    {
        e.Handled = true;
    }
}
