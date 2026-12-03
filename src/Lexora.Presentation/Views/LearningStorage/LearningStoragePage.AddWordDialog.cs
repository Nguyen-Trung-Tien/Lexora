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
    private async void OpenAddDialog_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsLoading || ViewModel.IsOperating)
        {
            _toastService?.ShowWarning(Loc.GetString("Storage_Toast_OperationInProgress"), Loc.GetString("Nav_LearningStorage"));
            return;
        }

        try
        {
            if (ViewModel.IsVocabTabSelected)
            {
                await ShowAddWordDialogAsync();
            }
            else
            {
                await ShowAddGrammarDialogAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] OpenAddDialog error: {ex.Message}");
            _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private async Task ShowAddWordDialogAsync()
    {
        var storedWordIds = (await _storageService.GetStoredWordIdsAsync()).ToHashSet();

        var searchBox = new TextBox
        {
            PlaceholderText = Loc.GetString("Storage_Dialog_AddVocabPlaceholder"),
            Margin = new Thickness(0, 0, 0, 6),
            CornerRadius = new CornerRadius(8)
        };

        var wordTemplate = (DataTemplate)Microsoft.UI.Xaml.Markup.XamlReader.Load(@"
            <DataTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
                <Grid Padding=""6,6"" ColumnDefinitions=""Auto,Auto,*,Auto,Auto"" ColumnSpacing=""10"">
                    <CheckBox IsChecked=""{Binding IsSelected, Mode=TwoWay}"" VerticalAlignment=""Center"" Margin=""0,0,2,0"" MinWidth=""28"" />
                    <Border Grid.Column=""1"" Width=""32"" Height=""32"" CornerRadius=""6"" Background=""{ThemeResource SubtleFillColorSecondaryBrush}"" VerticalAlignment=""Center"">
                        <FontIcon Glyph=""&#xE82D;"" FontSize=""13"" Foreground=""{ThemeResource AccentTextFillColorPrimaryBrush}"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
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

        var candidateCollection = new ObservableCollection<StorageCandidateItem>();

        var listView = new ListView
        {
            MaxHeight = 320,
            SelectionMode = ListViewSelectionMode.None,
            IsItemClickEnabled = true,
            ItemTemplate = wordTemplate,
            ItemsSource = candidateCollection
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
        string activeFilterChip = "All";
        var chipButtons = new List<Button>();
        var filterChipsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6
        };

        Button CreateVocabChip(string tag, string text, bool isDefault = false)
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

        var chipAll = CreateVocabChip("All", Loc.GetString("Storage_Dialog_FilterAll"), true);
        var chipWeak = CreateVocabChip("Weak", Loc.GetString("Storage_Dialog_FilterWeak"));
        var chipExam = CreateVocabChip("Exam", Loc.GetString("Storage_Dialog_FilterExam"));
        var chipA1A2 = CreateVocabChip("A1A2", Loc.GetString("Storage_Dialog_FilterA1A2"));
        var chipB1B2 = CreateVocabChip("B1B2", Loc.GetString("Storage_Dialog_FilterB1B2"));
        var chipC1C2 = CreateVocabChip("C1C2", Loc.GetString("Storage_Dialog_FilterC1C2"));

        filterChipsPanel.Children.Add(chipAll);
        filterChipsPanel.Children.Add(chipWeak);
        filterChipsPanel.Children.Add(chipExam);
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

        var activeTheme = GetActiveTheme();

        var dialog = new ContentDialog
        {
            Title = Loc.GetString("Storage_Dialog_AddMultipleVocabTitle"),
            Content = panel,
            PrimaryButtonText = Loc.GetString("Action_Add"),
            CloseButtonText = Loc.GetString("Action_Cancel"),
            DefaultButton = ContentDialogButton.Primary,
            IsPrimaryButtonEnabled = false,
            XamlRoot = this.XamlRoot,
            RequestedTheme = activeTheme
        };

        void UpdateSelectionUI()
        {
            txtSelectedCount.Text = string.Format(
                "{0} • " + Loc.GetString("Storage_Dialog_SelectedCount"),
                string.Format(Loc.GetString("Storage_Dialog_AvailableCount"), candidateCollection.Count),
                selectedCandidateIds.Count);

            dialog.IsPrimaryButtonEnabled = selectedCandidateIds.Count > 0;
            dialog.PrimaryButtonText = selectedCandidateIds.Count > 0
                ? string.Format(Loc.GetString("Storage_Dialog_AddMultipleBtn"), selectedCandidateIds.Count)
                : Loc.GetString("Action_Add");
        }

        async Task ExecuteVocabQueryAsync(string? queryText, CancellationToken token = default)
        {
            var q = queryText?.Trim() ?? string.Empty;
            var normQ = Lexora.Domain.Common.SearchTextHelper.Normalize(q);

            IReadOnlyList<WordDto> fetchedWords;

            if (string.IsNullOrWhiteSpace(q))
            {
                fetchedWords = activeFilterChip switch
                {
                    "Weak" => await _vocabService.SearchWordsAsync(isWeak: true, pageSize: 250, cancellationToken: token),
                    "Exam" => await _vocabService.SearchWordsAsync(examType: ExamType.Ielts, pageSize: 200, cancellationToken: token),
                    "A1A2" => await _vocabService.SearchWordsAsync(level: CefrLevel.A1, pageSize: 200, cancellationToken: token),
                    "B1B2" => await _vocabService.SearchWordsAsync(level: CefrLevel.B1, pageSize: 200, cancellationToken: token),
                    "C1C2" => await _vocabService.SearchWordsAsync(level: CefrLevel.C1, pageSize: 200, cancellationToken: token),
                    _ => await _vocabService.SearchWordsAsync(pageSize: 250, cancellationToken: token)
                };
            }
            else
            {
                fetchedWords = await _vocabService.SearchWordsAsync(search: q, pageSize: 300, cancellationToken: token);
            }

            await DispatcherQueue.EnsureOnUIThreadAsync();
            if (token.IsCancellationRequested) return;

            var candidates = fetchedWords.Where(w => !storedWordIds.Contains(w.Id)).ToList();

            List<StorageCandidateItem> rankedList;

            if (!string.IsNullOrWhiteSpace(normQ))
            {
                rankedList = candidates
                    .Select(w =>
                    {
                        var normTerm = Lexora.Domain.Common.SearchTextHelper.Normalize(w.Term);
                        double score = 0;
                        string matchReason = string.Empty;

                        if (string.Equals(normTerm, normQ, StringComparison.OrdinalIgnoreCase))
                        {
                            score = 1000.0;
                            matchReason = Loc.GetString("Storage_Dialog_MatchExact");
                        }
                        else if (normTerm.StartsWith(normQ, StringComparison.OrdinalIgnoreCase))
                        {
                            score = 800.0 - Math.Min(100, (normTerm.Length - normQ.Length) * 2);
                            matchReason = Loc.GetString("Storage_Dialog_MatchPrefix");
                        }
                        else if (IsWordBoundaryMatch(normTerm, normQ))
                        {
                            score = 650.0;
                            matchReason = Loc.GetString("Storage_Dialog_MatchPrefix");
                        }
                        else if (normTerm.Contains(normQ, StringComparison.OrdinalIgnoreCase))
                        {
                            score = 500.0;
                        }
                        else
                        {
                            if (w.Meanings != null)
                            {
                                foreach (var m in w.Meanings)
                                {
                                    var normVi = Lexora.Domain.Common.SearchTextHelper.Normalize(m.DefinitionVi);
                                    var normEn = Lexora.Domain.Common.SearchTextHelper.Normalize(m.DefinitionEn);
                                    if (normVi.Equals(normQ, StringComparison.OrdinalIgnoreCase) || normEn.Equals(normQ, StringComparison.OrdinalIgnoreCase))
                                    {
                                        score = Math.Max(score, 450.0);
                                        matchReason = Loc.GetString("Storage_Dialog_MatchMeaning");
                                        break;
                                    }
                                    if (normVi.StartsWith(normQ, StringComparison.OrdinalIgnoreCase) || normEn.StartsWith(normQ, StringComparison.OrdinalIgnoreCase))
                                    {
                                        score = Math.Max(score, 400.0);
                                        matchReason = Loc.GetString("Storage_Dialog_MatchMeaning");
                                        break;
                                    }
                                    if (normVi.Contains(normQ, StringComparison.OrdinalIgnoreCase) || normEn.Contains(normQ, StringComparison.OrdinalIgnoreCase))
                                    {
                                        score = Math.Max(score, 300.0);
                                        matchReason = Loc.GetString("Storage_Dialog_MatchMeaning");
                                        break;
                                    }
                                }
                            }
                        }

                        return new StorageCandidateItem
                        {
                            Id = w.Id,
                            Title = w.Term,
                            Subtitle = w.Meanings?.FirstOrDefault()?.DefinitionVi ?? w.PhoneticUs ?? string.Empty,
                            Badge = w.Level.ToString(),
                            MatchReason = matchReason,
                            RelevanceScore = score,
                            IsSelected = selectedCandidateIds.Contains(w.Id)
                        };
                    })
                    .OrderByDescending(item => item.RelevanceScore)
                    .ThenBy(item => item.Title)
                    .ToList();
            }
            else
            {
                rankedList = candidates
                    .Select(w => new StorageCandidateItem
                    {
                        Id = w.Id,
                        Title = w.Term,
                        Subtitle = w.Meanings?.FirstOrDefault()?.DefinitionVi ?? w.PhoneticUs ?? string.Empty,
                        Badge = w.Level.ToString(),
                        IsSelected = selectedCandidateIds.Contains(w.Id)
                    })
                    .OrderBy(item => item.Title)
                    .ToList();
            }

            candidateCollection.Clear();
            foreach (var item in rankedList)
            {
                item.PropertyChanged += (sender, args) =>
                {
                    if (args.PropertyName == nameof(StorageCandidateItem.IsSelected))
                    {
                        if (item.IsSelected) selectedCandidateIds.Add(item.Id);
                        else selectedCandidateIds.Remove(item.Id);
                        UpdateSelectionUI();
                    }
                };
                candidateCollection.Add(item);
            }

            UpdateSelectionUI();

            txtEmpty.Text = string.IsNullOrWhiteSpace(searchBox.Text)
                ? Loc.GetString("Storage_Dialog_NoItemsAvailable")
                : Loc.GetString("Storage_Dialog_AllItemsAlreadyAdded");
            txtEmpty.Visibility = candidateCollection.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (candidateCollection.Count == 0 && !string.IsNullOrWhiteSpace(q))
            {
                var suggestions = await _vocabService.GetClosestSuggestionsAsync(q, 3, token);
                await DispatcherQueue.EnsureOnUIThreadAsync();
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
            chip.Click += async (s, e) =>
            {
                activeFilterChip = (string)chip.Tag;
                foreach (var b in chipButtons)
                {
                    b.Style = (b == chip)
                        ? (Style)App.Current.Resources["AccentButtonStyle"]
                        : (Style)App.Current.Resources["SubtleButtonStyle"];
                }
                await ExecuteVocabQueryAsync(searchBox.Text);
            };
        }

        async void OnVocabQuickAddClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is StorageCandidateItem candidate)
            {
                if (candidate.IsAdding) return;
                candidate.IsAdding = true;
                btn.IsEnabled = false;

                try
                {
                    int added = await ViewModel.AddWordsToStorageAsync(new[] { candidate.Id }, string.IsNullOrWhiteSpace(noteBox.Text) ? null : noteBox.Text);
                    if (added > 0)
                    {
                        storedWordIds.Add(candidate.Id);
                        selectedCandidateIds.Remove(candidate.Id);
                        candidateCollection.Remove(candidate);
                        UpdateSelectionUI();
                        txtEmpty.Visibility = candidateCollection.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                        _toastService?.ShowSuccess(string.Format(Loc.GetString("Storage_Dialog_AddedItemToast"), candidate.Title), Loc.GetString("Nav_LearningStorage"));
                    }
                    else
                    {
                        _toastService?.ShowWarning(Loc.GetString("Storage_Toast_AlreadyInStorage"), Loc.GetString("Nav_LearningStorage"));
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] VocabQuickAdd error: {ex.Message}");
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
                    quickAddBtn.Click -= OnVocabQuickAddClick;
                    quickAddBtn.Click += OnVocabQuickAddClick;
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
            foreach (var item in candidateCollection)
            {
                item.IsSelected = true;
                selectedCandidateIds.Add(item.Id);
            }
            UpdateSelectionUI();
        };

        btnDeselectAll.Click += (s, e) =>
        {
            foreach (var item in candidateCollection)
            {
                item.IsSelected = false;
            }
            selectedCandidateIds.Clear();
            UpdateSelectionUI();
        };

        CancellationTokenSource? dialogSearchCts = null;
        DispatcherTimer? dialogDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        dialogDebounceTimer.Tick += async (s, e) =>
        {
            dialogDebounceTimer.Stop();
            dialogSearchCts?.Cancel();
            dialogSearchCts?.Dispose();
            dialogSearchCts = new CancellationTokenSource();
            var token = dialogSearchCts.Token;

            try
            {
                await ExecuteVocabQueryAsync(searchBox.Text, token);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] Candidate search error: {ex.Message}");
            }
        };

        searchBox.TextChanged += (s, e) =>
        {
            dialogDebounceTimer.Stop();
            dialogDebounceTimer.Start();
        };

        string? noteText = null;
        dialog.PrimaryButtonClick += (s, args) =>
        {
            dialogDebounceTimer.Stop();
            dialogSearchCts?.Cancel();
            noteText = noteBox.Text;
        };

        await ExecuteVocabQueryAsync(string.Empty);

        var res = await dialog.ShowAsyncSafe(this.XamlRoot);
        dialogDebounceTimer.Stop();
        dialogSearchCts?.Cancel();
        dialogSearchCts?.Dispose();
        await DispatcherQueue.EnsureOnUIThreadAsync();

        if (res == ContentDialogResult.Primary && selectedCandidateIds.Count > 0)
        {
            var idsToAdd = selectedCandidateIds.ToList();
            try
            {
                int addedCount = await ViewModel.AddWordsToStorageAsync(idsToAdd, string.IsNullOrWhiteSpace(noteText) ? null : noteText);
                if (addedCount > 0)
                {
                    _toastService?.ShowSuccess(string.Format(Loc.GetString("Storage_Toast_BulkAddedVocab"), addedCount), Loc.GetString("Nav_LearningStorage"));
                }
                else
                {
                    _toastService?.ShowWarning(Loc.GetString("Storage_Toast_AlreadyInStorage"), Loc.GetString("Nav_LearningStorage"));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] MoveWordsToStorage error: {ex.Message}");
                _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
            }
        }
    }
}
