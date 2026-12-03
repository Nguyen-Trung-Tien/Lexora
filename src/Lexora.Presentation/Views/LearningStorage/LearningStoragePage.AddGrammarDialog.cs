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

public sealed partial class LearningStoragePage
{
    private async Task ShowAddGrammarDialogAsync()
    {
        var storedGrammarIds = (await _storageService.GetStoredGrammarRuleIdsAsync()).ToHashSet();

        var searchBox = new TextBox
        {
            PlaceholderText = Loc.GetString("Storage_Dialog_AddGrammarPlaceholder"),
            Margin = new Thickness(0, 0, 0, 6),
            CornerRadius = new CornerRadius(8)
        };

        var grammarTemplate = (DataTemplate)Microsoft.UI.Xaml.Markup.XamlReader.Load(@"
            <DataTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
                <Grid Padding=""6,6"" ColumnDefinitions=""Auto,Auto,*,Auto,Auto"" ColumnSpacing=""10"">
                    <CheckBox IsChecked=""{Binding IsSelected, Mode=TwoWay}"" VerticalAlignment=""Center"" Margin=""0,0,2,0"" MinWidth=""28"" />
                    <Border Grid.Column=""1"" Width=""32"" Height=""32"" CornerRadius=""6"" Background=""{ThemeResource SubtleFillColorSecondaryBrush}"" VerticalAlignment=""Center"">
                        <FontIcon Glyph=""&#xE8D2;"" FontSize=""13"" Foreground=""{ThemeResource AccentTextFillColorPrimaryBrush}"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <StackPanel Grid.Column=""2"" VerticalAlignment=""Center"" Spacing=""2"">
                        <StackPanel Orientation=""Horizontal"" Spacing=""6"">
                            <TextBlock Text=""{Binding Title}"" FontWeight=""SemiBold"" FontSize=""14"" Foreground=""{ThemeResource TextFillColorPrimaryBrush}"" VerticalAlignment=""Center"" />
                            <Border Background=""{ThemeResource AccentFillColorDefaultBrush}"" CornerRadius=""4"" Padding=""5,1"" Visibility=""{Binding MatchReasonVisibility}"" VerticalAlignment=""Center"">
                                <TextBlock Text=""{Binding MatchReason}"" FontSize=""9.5"" Foreground=""{ThemeResource TextOnAccentFillColorPrimaryBrush}"" FontWeight=""SemiBold"" />
                            </Border>
                        </StackPanel>
                        <TextBlock Text=""{Binding Subtitle}"" Foreground=""{ThemeResource TextFillColorSecondaryBrush}"" FontSize=""12"" TextTrimming=""CharacterEllipsis"" />
                    </StackPanel>
                    <Border Grid.Column=""3"" Background=""{ThemeResource SubtleFillColorSecondaryBrush}"" CornerRadius=""4"" Padding=""6,2"" VerticalAlignment=""Center"">
                        <TextBlock Text=""{Binding Badge}"" FontSize=""10"" Foreground=""{ThemeResource TextFillColorTertiaryBrush}"" />
                    </Border>
                    <Button x:Name=""QuickAddButton"" Grid.Column=""4"" Style=""{ThemeResource SubtleButtonStyle}"" CornerRadius=""6"" Padding=""8,4"" VerticalAlignment=""Center"">
                        <StackPanel Orientation=""Horizontal"" Spacing=""4"">
                            <FontIcon Glyph=""&#xE710;"" FontSize=""11"" Foreground=""{ThemeResource AccentTextFillColorPrimaryBrush}"" />
                            <TextBlock Text=""" + System.Security.SecurityElement.Escape(Loc.GetString("Storage_Dialog_QuickAdd")) + @""" FontSize=""11"" FontWeight=""SemiBold"" Foreground=""{ThemeResource AccentTextFillColorPrimaryBrush}"" />
                        </StackPanel>
                    </Button>
                </Grid>
            </DataTemplate>");

        var grammarCollection = new ObservableCollection<StorageCandidateItem>();

        var listView = new ListView
        {
            MaxHeight = 320,
            SelectionMode = ListViewSelectionMode.None,
            IsItemClickEnabled = true,
            ItemTemplate = grammarTemplate,
            ItemsSource = grammarCollection
        };

        var selectedCandidateIds = new HashSet<Guid>();

        var btnSelectAll = new Button
        {
            Content = Loc.GetString("Storage_Dialog_SelectAll"),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 4, 10, 4),
            FontSize = 12
        };

        var btnDeselectAll = new Button
        {
            Content = Loc.GetString("Storage_Dialog_DeselectAll"),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 4, 10, 4),
            FontSize = 12
        };

        var txtSelectedCount = new TextBlock
        {
            Text = string.Format(Loc.GetString("Storage_Dialog_SelectedCount"), 0),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            FontSize = 12,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
        };

        var actionsBar = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            },
            ColumnSpacing = 8,
            Margin = new Thickness(0, 0, 0, 8)
        };
        actionsBar.Children.Add(btnSelectAll);
        Grid.SetColumn(btnSelectAll, 0);
        actionsBar.Children.Add(btnDeselectAll);
        Grid.SetColumn(btnDeselectAll, 1);
        actionsBar.Children.Add(txtSelectedCount);
        Grid.SetColumn(txtSelectedCount, 2);

        var txtEmpty = new TextBlock
        {
            Text = Loc.GetString("Storage_Dialog_AllItemsAlreadyAdded"),
            FontSize = 12,
            FontStyle = Windows.UI.Text.FontStyle.Italic,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)App.Current.Resources["TextFillColorSecondaryBrush"],
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 12, 0, 12),
            Visibility = Visibility.Collapsed
        };

        var noteBox = new TextBox
        {
            PlaceholderText = Loc.GetString("Storage_Dialog_AddNotePlaceholder"),
            Margin = new Thickness(0, 10, 0, 0),
            CornerRadius = new CornerRadius(8)
        };

        // Filter / Suggestion Chips
        string activeGrammarChip = "All";
        var chipButtons = new List<Button>();
        var filterChipsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6
        };

        Button CreateGrammarChip(string tag, string text, bool isDefault = false)
        {
            var chip = new Button
            {
                Content = text,
                Tag = tag,
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(10, 3, 10, 3),
                FontSize = 11.5
            };
            chip.Style = isDefault
                ? (Style)App.Current.Resources["AccentButtonStyle"]
                : (Style)App.Current.Resources["SubtleButtonStyle"];
            chipButtons.Add(chip);
            return chip;
        }

        var chipAll = CreateGrammarChip("All", Loc.GetString("Storage_Dialog_FilterAll"), true);
        var chipCore = CreateGrammarChip("Core", Loc.GetString("Storage_Dialog_FilterCore"));
        var chipA1A2 = CreateGrammarChip("A1A2", Loc.GetString("Storage_Dialog_FilterA1A2"));
        var chipB1B2 = CreateGrammarChip("B1B2", Loc.GetString("Storage_Dialog_FilterB1B2"));
        var chipC1C2 = CreateGrammarChip("C1C2", Loc.GetString("Storage_Dialog_FilterC1C2"));

        filterChipsPanel.Children.Add(chipAll);
        filterChipsPanel.Children.Add(chipCore);
        filterChipsPanel.Children.Add(chipA1A2);
        filterChipsPanel.Children.Add(chipB1B2);
        filterChipsPanel.Children.Add(chipC1C2);

        var chipScrollViewer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Disabled,
            Content = filterChipsPanel,
            Margin = new Thickness(0, 0, 0, 6)
        };

        // Did-You-Mean Bar
        var didYouMeanPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Margin = new Thickness(0, 0, 0, 6),
            Visibility = Visibility.Collapsed
        };
        var didYouMeanIcon = new FontIcon
        {
            Glyph = "\uE7BE",
            FontSize = 12,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)App.Current.Resources["AccentTextFillColorPrimaryBrush"],
            VerticalAlignment = VerticalAlignment.Center
        };
        var didYouMeanLabel = new TextBlock
        {
            Text = Loc.GetString("Storage_Dialog_DidYouMean"),
            FontSize = 11.5,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)App.Current.Resources["TextFillColorSecondaryBrush"],
            VerticalAlignment = VerticalAlignment.Center
        };
        var didYouMeanButtonsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center
        };
        didYouMeanPanel.Children.Add(didYouMeanIcon);
        didYouMeanPanel.Children.Add(didYouMeanLabel);
        didYouMeanPanel.Children.Add(didYouMeanButtonsPanel);

        var panel = new StackPanel { Spacing = 4, MinWidth = 480, MaxWidth = 560 };
        panel.Children.Add(searchBox);
        panel.Children.Add(chipScrollViewer);
        panel.Children.Add(didYouMeanPanel);
        panel.Children.Add(actionsBar);
        panel.Children.Add(txtEmpty);
        panel.Children.Add(listView);
        panel.Children.Add(noteBox);

        var activeGrammarTheme = GetActiveTheme();

        var dialog = new ContentDialog
        {
            Title = Loc.GetString("Storage_Dialog_AddMultipleGrammarTitle"),
            Content = panel,
            PrimaryButtonText = Loc.GetString("Action_Add"),
            CloseButtonText = Loc.GetString("Action_Cancel"),
            DefaultButton = ContentDialogButton.Primary,
            IsPrimaryButtonEnabled = false,
            XamlRoot = this.XamlRoot,
            RequestedTheme = activeGrammarTheme
        };

        void UpdateGrammarSelectionUI()
        {
            txtSelectedCount.Text = string.Format(
                "{0} • " + Loc.GetString("Storage_Dialog_SelectedCount"),
                string.Format(Loc.GetString("Storage_Dialog_AvailableCount"), grammarCollection.Count),
                selectedCandidateIds.Count);

            dialog.IsPrimaryButtonEnabled = selectedCandidateIds.Count > 0;
            dialog.PrimaryButtonText = selectedCandidateIds.Count > 0
                ? string.Format(Loc.GetString("Storage_Dialog_AddMultipleBtn"), selectedCandidateIds.Count)
                : Loc.GetString("Action_Add");
        }

        var allRules = await _grammarService.GetAllRulesAsync();
        await DispatcherQueue.EnsureOnUIThreadAsync();
        var candidateRules = allRules.Where(r => !storedGrammarIds.Contains(r.Id)).ToList();

        void ExecuteGrammarQuery(string? queryText)
        {
            var q = queryText?.Trim() ?? string.Empty;
            var normQ = Lexora.Domain.Common.SearchTextHelper.Normalize(q);

            var pool = candidateRules.Where(r => !storedGrammarIds.Contains(r.Id));

            if (string.IsNullOrWhiteSpace(normQ))
            {
                pool = activeGrammarChip switch
                {
                    "Core" => pool.Where(r => IsCoreGrammarRule(r)),
                    "A1A2" => pool.Where(r => r.Level == CefrLevel.A1 || r.Level == CefrLevel.A2),
                    "B1B2" => pool.Where(r => r.Level == CefrLevel.B1 || r.Level == CefrLevel.B2),
                    "C1C2" => pool.Where(r => r.Level == CefrLevel.C1 || r.Level == CefrLevel.C2),
                    _ => pool
                };
            }

            var poolList = pool.ToList();
            List<StorageCandidateItem> rankedList;

            if (!string.IsNullOrWhiteSpace(normQ))
            {
                rankedList = poolList
                    .Select(r =>
                    {
                        var normTitle = Lexora.Domain.Common.SearchTextHelper.Normalize(r.Title);
                        var normStruct = Lexora.Domain.Common.SearchTextHelper.Normalize(r.Structure);
                        var normExpl = Lexora.Domain.Common.SearchTextHelper.Normalize(r.ExplanationVi);
                        var normTopic = Lexora.Domain.Common.SearchTextHelper.Normalize(r.Topic);

                        double score = 0;
                        string matchReason = string.Empty;

                        if (string.Equals(normTitle, normQ, StringComparison.OrdinalIgnoreCase))
                        {
                            score = 1000.0;
                            matchReason = Loc.GetString("Storage_Dialog_MatchExact");
                        }
                        else if (normTitle.StartsWith(normQ, StringComparison.OrdinalIgnoreCase))
                        {
                            score = 800.0 - Math.Min(100, (normTitle.Length - normQ.Length) * 2);
                            matchReason = Loc.GetString("Storage_Dialog_MatchPrefix");
                        }
                        else if (normStruct.Contains(normQ, StringComparison.OrdinalIgnoreCase))
                        {
                            score = 650.0;
                            matchReason = Loc.GetString("Storage_Dialog_MatchStructure");
                        }
                        else if (normTitle.Contains(normQ, StringComparison.OrdinalIgnoreCase))
                        {
                            score = 550.0;
                        }
                        else if (normExpl.Contains(normQ, StringComparison.OrdinalIgnoreCase))
                        {
                            score = 450.0;
                            matchReason = Loc.GetString("Storage_Dialog_MatchMeaning");
                        }
                        else if (!string.IsNullOrEmpty(normTopic) && normTopic.Contains(normQ, StringComparison.OrdinalIgnoreCase))
                        {
                            score = 350.0;
                        }

                        return new StorageCandidateItem
                        {
                            Id = r.Id,
                            Title = r.Title,
                            Subtitle = $"{r.Structure} • {r.ExplanationVi}",
                            Badge = r.Level.ToString(),
                            MatchReason = matchReason,
                            RelevanceScore = score,
                            IsSelected = selectedCandidateIds.Contains(r.Id)
                        };
                    })
                    .Where(item => item.RelevanceScore > 0)
                    .OrderByDescending(item => item.RelevanceScore)
                    .ThenBy(item => item.Title)
                    .ToList();
            }
            else
            {
                rankedList = poolList
                    .Select(r => new StorageCandidateItem
                    {
                        Id = r.Id,
                        Title = r.Title,
                        Subtitle = $"{r.Structure} • {r.ExplanationVi}",
                        Badge = r.Level.ToString(),
                        IsSelected = selectedCandidateIds.Contains(r.Id)
                    })
                    .OrderBy(item => item.Title)
                    .ToList();
            }

            grammarCollection.Clear();
            foreach (var item in rankedList)
            {
                item.PropertyChanged += (sender, args) =>
                {
                    if (args.PropertyName == nameof(StorageCandidateItem.IsSelected))
                    {
                        if (item.IsSelected) selectedCandidateIds.Add(item.Id);
                        else selectedCandidateIds.Remove(item.Id);
                        UpdateGrammarSelectionUI();
                    }
                };
                grammarCollection.Add(item);
            }

            UpdateGrammarSelectionUI();

            txtEmpty.Text = string.IsNullOrWhiteSpace(searchBox.Text)
                ? Loc.GetString("Storage_Dialog_NoItemsAvailable")
                : Loc.GetString("Storage_Dialog_AllItemsAlreadyAdded");
            txtEmpty.Visibility = grammarCollection.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (grammarCollection.Count == 0 && !string.IsNullOrWhiteSpace(q) && _smartSearchService != null)
            {
                var suggestions = _smartSearchService.FindClosestGrammarRuleSuggestions(q, candidateRules, maxSuggestions: 3);
                if (suggestions != null && suggestions.Count > 0)
                {
                    didYouMeanButtonsPanel.Children.Clear();
                    foreach (var sug in suggestions)
                    {
                        var sugBtn = new Button
                        {
                            Content = sug,
                            Style = (Style)App.Current.Resources["SubtleButtonStyle"],
                            Padding = new Thickness(8, 2, 8, 2),
                            FontSize = 11,
                            CornerRadius = new CornerRadius(10)
                        };
                        sugBtn.Click += (s, e) =>
                        {
                            searchBox.Text = sug;
                            searchBox.SelectionStart = sug.Length;
                        };
                        didYouMeanButtonsPanel.Children.Add(sugBtn);
                    }
                    didYouMeanPanel.Visibility = Visibility.Visible;
                }
                else
                {
                    didYouMeanPanel.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                didYouMeanPanel.Visibility = Visibility.Collapsed;
            }
        }

        foreach (var chip in chipButtons)
        {
            chip.Click += (s, e) =>
            {
                activeGrammarChip = (string)chip.Tag;
                foreach (var b in chipButtons)
                {
                    b.Style = (b == chip)
                        ? (Style)App.Current.Resources["AccentButtonStyle"]
                        : (Style)App.Current.Resources["SubtleButtonStyle"];
                }
                ExecuteGrammarQuery(searchBox.Text);
            };
        }

        async void OnGrammarQuickAddClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is StorageCandidateItem candidate)
            {
                if (candidate.IsAdding) return;
                candidate.IsAdding = true;
                btn.IsEnabled = false;

                try
                {
                    int added = await ViewModel.AddGrammarsToStorageAsync(new[] { candidate.Id }, string.IsNullOrWhiteSpace(noteBox.Text) ? null : noteBox.Text);
                    if (added > 0)
                    {
                        storedGrammarIds.Add(candidate.Id);
                        selectedCandidateIds.Remove(candidate.Id);
                        grammarCollection.Remove(candidate);
                        UpdateGrammarSelectionUI();
                        txtEmpty.Visibility = grammarCollection.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                        _toastService?.ShowSuccess(string.Format(Loc.GetString("Storage_Dialog_AddedItemToast"), candidate.Title), Loc.GetString("Nav_LearningStorage"));
                    }
                    else
                    {
                        _toastService?.ShowWarning(Loc.GetString("Storage_Toast_AlreadyInStorage"), Loc.GetString("Nav_LearningStorage"));
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] GrammarQuickAdd error: {ex.Message}");
                    _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
                    btn.IsEnabled = true;
                    candidate.IsAdding = false;
                }
            }
        }

        listView.ContainerContentChanging += (sender, args) =>
        {
            if (args.ItemContainer?.ContentTemplateRoot is Grid root)
            {
                var quickAddBtn = root.FindName("QuickAddButton") as Button;
                if (quickAddBtn != null)
                {
                    ToolTipService.SetToolTip(quickAddBtn, Loc.GetString("Storage_Dialog_QuickAddTooltip"));
                    quickAddBtn.Click -= OnGrammarQuickAddClick;
                    quickAddBtn.Click += OnGrammarQuickAddClick;
                }
            }
        };

        listView.ItemClick += (s, e) =>
        {
            if (e.ClickedItem is StorageCandidateItem candidate)
            {
                candidate.IsSelected = !candidate.IsSelected;
            }
        };

        btnSelectAll.Click += (s, e) =>
        {
            foreach (var item in grammarCollection)
            {
                item.IsSelected = true;
                selectedCandidateIds.Add(item.Id);
            }
            UpdateGrammarSelectionUI();
        };

        btnDeselectAll.Click += (s, e) =>
        {
            foreach (var item in grammarCollection)
            {
                item.IsSelected = false;
            }
            selectedCandidateIds.Clear();
            UpdateGrammarSelectionUI();
        };

        searchBox.TextChanged += (s, e) =>
        {
            ExecuteGrammarQuery(searchBox.Text);
        };

        ExecuteGrammarQuery(string.Empty);

        string? noteText = null;
        dialog.PrimaryButtonClick += (s, args) =>
        {
            noteText = noteBox.Text;
        };

        var res = await dialog.ShowAsyncSafe(this.XamlRoot);
        await DispatcherQueue.EnsureOnUIThreadAsync();

        if (res == ContentDialogResult.Primary && selectedCandidateIds.Count > 0)
        {
            var idsToAdd = selectedCandidateIds.ToList();
            try
            {
                int addedCount = await ViewModel.AddGrammarsToStorageAsync(idsToAdd, string.IsNullOrWhiteSpace(noteText) ? null : noteText);
                if (addedCount > 0)
                {
                    _toastService?.ShowSuccess(string.Format(Loc.GetString("Storage_Toast_BulkAddedGrammar"), addedCount), Loc.GetString("Nav_LearningStorage"));
                }
                else
                {
                    _toastService?.ShowWarning(Loc.GetString("Storage_Toast_AlreadyInStorage"), Loc.GetString("Nav_LearningStorage"));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] MoveGrammarToStorage error: {ex.Message}");
                _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
            }
        }
    }

    private static bool IsWordBoundaryMatch(string text, string query)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(query)) return false;
        int idx = text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return false;
        bool leftBoundary = idx == 0 || !char.IsLetterOrDigit(text[idx - 1]);
        int endIdx = idx + query.Length;
        bool rightBoundary = endIdx == text.Length || !char.IsLetterOrDigit(text[endIdx]);
        return leftBoundary && rightBoundary;
    }

    private static bool IsCoreGrammarRule(GrammarRuleDto r)
    {
        var title = r.Title.ToLowerInvariant();
        var topic = (r.Topic ?? string.Empty).ToLowerInvariant();
        return title.Contains("tense") || title.Contains("thì") ||
               title.Contains("present") || title.Contains("past") || title.Contains("perfect") ||
               title.Contains("passive") || title.Contains("bị động") ||
               title.Contains("condition") || title.Contains("điều kiện") ||
               title.Contains("relative") || title.Contains("quan hệ") ||
               title.Contains("modal") || title.Contains("inversion") ||
               topic.Contains("tense") || topic.Contains("clause") || topic.Contains("passive");
    }
}
