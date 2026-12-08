using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Lexora.Application.DTOs.MemoryTips;
using Lexora.Application.Interfaces.MemoryTips;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels.MemoryTips;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Windows.ApplicationModel.DataTransfer;

namespace Lexora.Presentation.Views.MemoryTips;

public sealed partial class MemoryTipsPage : Page, ILocalizableView, IThemeAwareView
{
    public MemoryTipsViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IMemoryTipService _tipService;
    private readonly IThemeService _themeService;
    private readonly EventHandler<ElementTheme> _themeChangedHandler;
    private readonly ObservableCollection<MemoryTipDto> _gridCol0 = new();
    private readonly ObservableCollection<MemoryTipDto> _gridCol1 = new();
    private readonly ObservableCollection<MemoryTipDto> _gridCol2 = new();
    private DebouncedAction? _gridResizeDebounce;
    private int _activeGridColumns = -1;

    public MemoryTipsPage()
    {
        NavigationCacheMode = NavigationCacheMode.Required;

        ViewModel = App.Current.Services.GetRequiredService<MemoryTipsViewModel>();
        var scopeProvider = App.GetScopeProviderFor(ViewModel);
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();
        _tipService = scopeProvider.GetRequiredService<IMemoryTipService>();
        _themeService = App.Current.Services.GetRequiredService<IThemeService>();

        InitializeComponent();

        if (_themeService.CurrentTheme != ElementTheme.Default)
        {
            RequestedTheme = _themeService.CurrentTheme;
        }

        ActualThemeChanged += Page_ActualThemeChanged;
        _themeChangedHandler = (s, theme) => OnThemeChanged();
        _themeService.ThemeChanged += _themeChangedHandler;

        Loaded += OnPageLoaded;
        Unloaded += OnPageUnloaded;
    }

    private void Page_ActualThemeChanged(FrameworkElement sender, object args) => OnThemeChanged();

    private void OnPageSizeChanged(object sender, SizeChangedEventArgs e)
        => _gridResizeDebounce?.Trigger();

    private void Tips_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => RebuildCardColumns(force: true);

    private void RebuildCardColumns(bool force = false)
    {
        if (TipsCardMasonryGrid == null || CardsCol1 == null || CardsCol2 == null) return;

        double width = ActualWidth > 0 ? ActualWidth : (XamlRoot?.Size.Width ?? 1280);
        int colCount = ResponsiveBreakpoints.Resolve(width) switch
        {
            ResponsiveBreakpoint.Expanded => 3,
            ResponsiveBreakpoint.Medium => 2,
            _ => 1
        };

        if (!force && colCount == _activeGridColumns)
        {
            return;
        }

        _activeGridColumns = colCount;

        CardsCol1.Width = colCount >= 2 ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        CardsCol2.Width = colCount >= 3 ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        TipsGridCol1.Visibility = colCount >= 2 ? Visibility.Visible : Visibility.Collapsed;
        TipsGridCol2.Visibility = colCount >= 3 ? Visibility.Visible : Visibility.Collapsed;

        _gridCol0.Clear();
        _gridCol1.Clear();
        _gridCol2.Clear();

        var tips = ViewModel.Tips;
        for (int i = 0; i < tips.Count; i++)
        {
            int targetCol = i % colCount;
            switch (targetCol)
            {
                case 0: _gridCol0.Add(tips[i]); break;
                case 1: _gridCol1.Add(tips[i]); break;
                default: _gridCol2.Add(tips[i]); break;
            }
        }
    }

    private void OnPageUnloaded(object sender, RoutedEventArgs e)
    {
        ActualThemeChanged -= Page_ActualThemeChanged;
        _themeService.ThemeChanged -= _themeChangedHandler;
        SizeChanged -= OnPageSizeChanged;
        ViewModel.Tips.CollectionChanged -= Tips_CollectionChanged;
        _gridResizeDebounce?.Cancel();
        _gridResizeDebounce?.Dispose();
        _gridResizeDebounce = null;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        RegisterShortcuts();
        OnLanguageChanged();
        OnThemeChanged();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        App.Current.Services.GetService<IShortcutManager>()?.UnregisterPageShortcuts(typeof(MemoryTipsPage));
    }

    private void RegisterShortcuts()
    {
        var sm = App.Current.Services.GetService<IShortcutManager>();
        if (sm == null) return;

        sm.RegisterPageShortcuts(typeof(MemoryTipsPage), new[]
        {
            new ShortcutDefinition
            {
                Id = "MemoryTips.AddTip",
                Gesture = new ShortcutGesture(ShortcutKey.N, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(MemoryTipsPage),
                DescriptionKey = "MemoryTips_AddButton",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = true,
                AllowWhenDialogActive = false,
                ExecuteAsync = () =>
                {
                    BtnAddTip_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "MemoryTips.FocusSearch",
                Gesture = new ShortcutGesture(ShortcutKey.F, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(MemoryTipsPage),
                DescriptionKey = "MemoryTips_SearchPlaceholder",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = true,
                AllowWhenDialogActive = false,
                ExecuteAsync = () =>
                {
                    SearchBox.Focus(FocusState.Programmatic);
                    return Task.CompletedTask;
                }
            }
        });
    }

    private async void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _gridResizeDebounce ??= new DebouncedAction(
                DispatcherQueue,
                TimeSpan.FromMilliseconds(60),
                () => RebuildCardColumns(force: false));

            SizeChanged -= OnPageSizeChanged;
            SizeChanged += OnPageSizeChanged;
            ViewModel.Tips.CollectionChanged -= Tips_CollectionChanged;
            ViewModel.Tips.CollectionChanged += Tips_CollectionChanged;

            ApplyLocalization();
            OnThemeChanged();
            await ViewModel.InitializeAsync();
            RebuildCardColumns(force: true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MemoryTipsPage] OnPageLoaded error: {ex.Message}");
        }
    }

    public void OnLanguageChanged()
    {
        if (DispatcherQueue.HasThreadAccess)
        {
            ApplyLocalization();
        }
        else
        {
            DispatcherQueue.TryEnqueue(ApplyLocalization);
        }
    }

    public void OnThemeChanged()
    {
        void UpdateThemeUI()
        {
            if (_themeService.CurrentTheme != ElementTheme.Default)
            {
                RequestedTheme = _themeService.CurrentTheme;
            }
            UpdateViewModeButtons();
            UpdateFilterPillStyles();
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

    private void ApplyLocalization()
    {
        // Compact toolbar has no page title header; labels are updated via Bindings.Update().

        TextViewSplit.Text = Loc.GetString("MemoryTips_ViewSplit");
        TextViewGrid.Text = Loc.GetString("MemoryTips_ViewGrid");
        ToolTipService.SetToolTip(BtnViewSplit, Loc.GetString("MemoryTips_TooltipSplit"));
        ToolTipService.SetToolTip(BtnViewGrid, Loc.GetString("MemoryTips_TooltipGrid"));

        TextFilterAll.Text = Loc.GetString("MemoryTips_FilterAll");
        TextFilterPinned.Text = Loc.GetString("MemoryTips_FilterPinned");
        TextFilterTraps.Text = Loc.GetString("MemoryTips_FilterTraps");

        TextAddTip.Text = Loc.GetString("MemoryTips_AddButton");
        ToolTipService.SetToolTip(BtnRefresh, Loc.GetString("Action_Refresh"));
        SearchBox.PlaceholderText = Loc.GetString("MemoryTips_SearchPlaceholder");
        ToolTipService.SetToolTip(BtnResetFilters, Loc.GetString("MemoryTips_ResetFilters"));
        TextTipsCountSuffix.Text = Loc.GetString("MemoryTips_TipsCount");

        ComboCatAll.Content = Loc.GetString("MemoryTips_CategoryAll");
        ComboCatVocab.Content = Loc.GetString("TipCategory_Vocabulary");
        ComboCatGrammar.Content = Loc.GetString("TipCategory_Grammar");
        ComboCatTense.Content = Loc.GetString("TipCategory_Tenses");
        ComboCatExpr.Content = Loc.GetString("TipCategory_Expressions");
        ComboCatExam.Content = Loc.GetString("TipCategory_ExamStrategy");
        ComboCatPronounce.Content = Loc.GetString("TipCategory_General");

        ComboTechAll.Content = Loc.GetString("MemoryTips_TechniqueAll");
        ComboTechAcrostic.Content = Loc.GetString("MnemonicTechnique_Acrostic");
        ComboTechRhyme.Content = Loc.GetString("MnemonicTechnique_RhymeAndRhythm");
        ComboTechVisual.Content = Loc.GetString("MnemonicTechnique_VisualImagery");
        ComboTechStory.Content = Loc.GetString("MnemonicTechnique_Storytelling");
        ComboTechKeyword.Content = Loc.GetString("MnemonicTechnique_SoundAlike");
        ComboTechContrast.Content = Loc.GetString("MnemonicTechnique_Etymology");
        ComboTechChunking.Content = Loc.GetString("MnemonicTechnique_EliminationRule");
        ComboTechOther.Content = Loc.GetString("MnemonicTechnique_Other");

        ComboExamAll.Content = Loc.GetString("MemoryTips_ExamAll");

        TextPageSizeLabel.Text = Loc.GetString("MemoryTips_PageSize");
        TextPageSizeSuffix.Text = Loc.GetString("MemoryTips_PageSizeSuffix");
        ToolTipService.SetToolTip(BtnDetailCopyHook, Loc.GetString("MemoryTips_CopyHook"));
        ToolTipService.SetToolTip(BtnDetailPin, Loc.GetString("MemoryTips_Pin"));
        ToolTipService.SetToolTip(BtnDetailEdit, Loc.GetString("MemoryTips_Edit"));
        ToolTipService.SetToolTip(BtnDetailDelete, Loc.GetString("MemoryTips_Delete"));

        Bindings.Update();
    }

    private void UpdateViewModeButtons()
    {
        var cardBg = ThemeResourceHelper.GetThemeBrush("CardBackgroundFillColorDefaultBrush");
        var cardStroke = ThemeResourceHelper.GetThemeBrush("CardStrokeColorDefaultBrush");
        var accentText = ThemeResourceHelper.GetThemeBrush("AccentTextFillColorPrimaryBrush");
        var secondaryText = ThemeResourceHelper.GetThemeBrush("TextFillColorSecondaryBrush");
        var transparent = new SolidColorBrush(Microsoft.UI.Colors.Transparent);

        void ApplySegment(Button? btn, bool isActive)
        {
            if (btn == null) return;
            btn.Style = null;
            if (isActive)
            {
                btn.Background = cardBg;
                btn.BorderBrush = cardStroke;
                btn.BorderThickness = new Thickness(1);
                btn.Foreground = accentText;
            }
            else
            {
                btn.Background = transparent;
                btn.BorderBrush = transparent;
                btn.BorderThickness = new Thickness(0);
                btn.Foreground = secondaryText;
            }
        }

        ApplySegment(BtnViewSplit, ViewModel.IsSplitViewMode);
        ApplySegment(BtnViewGrid, ViewModel.IsGridViewMode);
    }

    private void UpdateFilterPillStyles()
    {
        SetPillStyle(ChipFilterAll, ViewModel.ActiveQuickFilter == 0);
        SetPillStyle(ChipFilterPinned, ViewModel.ActiveQuickFilter == 1);
        SetPillStyle(ChipFilterTraps, ViewModel.ActiveQuickFilter == 2);
    }

    private void SetPillStyle(Button? btn, bool isActive)
    {
        if (btn == null) return;
        btn.Style = (Style)App.Current.Resources[isActive ? "AccentButtonStyle" : "DefaultButtonStyle"];
    }

    private void BtnViewSplit_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SetSplitView();
        UpdateViewModeButtons();
    }

    private void BtnViewGrid_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SetGridView();
        UpdateViewModeButtons();
    }

    private async void PillFilterAll_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.FilterAllAsync();
            UpdateFilterPillStyles();
        }, nameof(PillFilterAll_Click));
    }

    private async void PillFilterPinned_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.FilterPinnedAsync();
            UpdateFilterPillStyles();
        }, nameof(PillFilterPinned_Click));
    }

    private async void PillFilterTraps_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.FilterTrapsAsync();
            UpdateFilterPillStyles();
        }, nameof(PillFilterTraps_Click));
    }

    private InfoBarSeverity GetInfoBarSeverity(bool isError) =>
        isError ? InfoBarSeverity.Error : InfoBarSeverity.Success;

    private readonly HashSet<Guid> _selectedTipIds = new();
    private bool _isSelectionMode;

    private void TipsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isSelectionMode)
        {
            foreach (var added in e.AddedItems.OfType<MemoryTipDto>())
            {
                _selectedTipIds.Add(added.Id);
            }
            foreach (var removed in e.RemovedItems.OfType<MemoryTipDto>())
            {
                _selectedTipIds.Remove(removed.Id);
            }
            UpdateTipSelectionSummary();
            return;
        }

        if (TipsListView.SelectedItem is MemoryTipDto selected)
        {
            ViewModel.SelectedTip = selected;
        }
    }

    private void SelectModeToggle_Click(object sender, RoutedEventArgs e)
    {
        _isSelectionMode = SelectModeToggle.IsChecked == true;
        TipsListView.SelectionMode = _isSelectionMode ? ListViewSelectionMode.Multiple : ListViewSelectionMode.Single;
        SelectionActionBar.Visibility = _isSelectionMode ? Visibility.Visible : Visibility.Collapsed;
        if (!_isSelectionMode)
        {
            _selectedTipIds.Clear();
        }
        UpdateTipSelectionSummary();
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        _selectedTipIds.Clear();
        foreach (var tip in ViewModel.Tips)
        {
            _selectedTipIds.Add(tip.Id);
        }
        TipsListView.SelectAll();
        UpdateTipSelectionSummary();
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        _selectedTipIds.Clear();
        TipsListView.SelectedItems.Clear();
        UpdateTipSelectionSummary();
    }

    private void UpdateTipSelectionSummary()
    {
        int count = _selectedTipIds.Count;
        SelectedCountText.Text = string.Format(Loc.GetString("Selection_SelectedCount"), count);
        BulkDeleteButton.IsEnabled = count > 0;
    }

    private async void BulkDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedTipIds.Count == 0) return;
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            var ids = _selectedTipIds.ToList();
            var confirmService = App.Current.Services.GetRequiredService<Controls.Shared.IConfirmDialogService>();
            var xamlRoot = Helpers.DialogHelper.ResolveXamlRoot(this.XamlRoot) ?? this.XamlRoot;
            bool confirmed = await confirmService.ShowConfirmAsync(
                xamlRoot,
                Loc.GetString("Action_DeleteSelected"),
                string.Format(Loc.GetString("MemoryTips_BulkDeleteConfirmMessage"), ids.Count),
                Loc.GetString("Action_Delete"),
                Loc.GetString("Action_Cancel"),
                isDanger: true);

            if (!confirmed) return;

            await ViewModel.DeleteSelectedTipsAsync(ids);
            _selectedTipIds.Clear();
            SelectModeToggle.IsChecked = false;
            _isSelectionMode = false;
            TipsListView.SelectionMode = ListViewSelectionMode.Single;
            SelectionActionBar.Visibility = Visibility.Collapsed;
            UpdateTipSelectionSummary();
        }, nameof(BulkDelete_Click));
    }

    private void OnDetailCopyHookClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedTip != null)
        {
            CopyMnemonicHook(ViewModel.SelectedTip.MnemonicHook);
        }
    }

    private void OnCardCopyHookClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: MemoryTipDto tip })
        {
            CopyMnemonicHook(tip.MnemonicHook);
        }
    }

    private void CopyMnemonicHook(string? hook)
    {
        if (string.IsNullOrWhiteSpace(hook)) return;
        try
        {
            var dataPackage = new DataPackage();
            dataPackage.SetText(hook);
            Clipboard.SetContent(dataPackage);
            ViewModel.ShowStatus(Loc.GetString("MemoryTips_CopySuccess"), isError: false);
        }
        catch
        {
            // Clipboard access fallback
        }
    }

    private async void OnDetailPinClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedTip != null)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.TogglePinAsync(ViewModel.SelectedTip), nameof(OnDetailPinClick));
        }
    }

    private async void OnDetailEditClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedTip != null)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => OpenEditorDialogAsync(ViewModel.SelectedTip), nameof(OnDetailEditClick));
        }
    }

    private void TipItem_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: MemoryTipDto tip } anchor) return;

        var flyout = new MenuFlyout();
        Helpers.ThemeSyncHelper.SetSyncTheme(flyout, true);
        var editItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Edit"), Icon = new FontIcon { Glyph = "\uE70F" } };
        editItem.Click += (_, _) =>
        {
            ViewModel.SelectedTip = tip;
            OnDetailEditClick(this, new RoutedEventArgs());
        };
        var deleteItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Icon = new FontIcon { Glyph = "\uE74D" } };
        deleteItem.Click += (_, _) =>
        {
            ViewModel.SelectedTip = tip;
            OnDetailDeleteClick(this, new RoutedEventArgs());
        };
        flyout.Items.Add(editItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(deleteItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
    }

    private void DeleteTipAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        if (_isSelectionMode && _selectedTipIds.Count > 0)
        {
            BulkDelete_Click(this, new RoutedEventArgs());
        }
        else if (ViewModel.SelectedTip != null)
        {
            OnDetailDeleteClick(this, new RoutedEventArgs());
        }
    }

    private async void OnDetailDeleteClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedTip != null)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ConfirmAndDeleteTipAsync(ViewModel.SelectedTip), nameof(OnDetailDeleteClick));
        }
    }

    private async void BtnAddTip_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new MemoryTipEditorDialog(Loc);
        var result = await dialog.ShowAsyncSafe(this.XamlRoot);
        if (result == ContentDialogResult.Primary && dialog.CreatedResult is not null)
        {
            try
            {
                var created = await _tipService.CreateAsync(dialog.CreatedResult);
                await ViewModel.OnTipCreatedOrUpdatedAsync(created);
                ViewModel.ShowStatus(Loc.GetString("MemoryTips_AddSuccess"), isError: false);
            }
            catch (Exception ex)
            {
                ViewModel.ShowStatus(ex.Message, isError: true);
            }
        }
    }

    private async void OnItemEditClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: MemoryTipDto tip })
        {
            await OpenEditorDialogAsync(tip);
        }
    }

    private async Task OpenEditorDialogAsync(MemoryTipDto tip)
    {
        var dialog = new MemoryTipEditorDialog(Loc, tip);
        var result = await dialog.ShowAsyncSafe(this.XamlRoot);
        if (result == ContentDialogResult.Primary && dialog.UpdatedResult is not null)
        {
            try
            {
                var updated = await _tipService.UpdateAsync(dialog.UpdatedResult);
                await ViewModel.OnTipCreatedOrUpdatedAsync(updated);
                ViewModel.ShowStatus(Loc.GetString("MemoryTips_UpdateSuccess"), isError: false);
            }
            catch (Exception ex)
            {
                ViewModel.ShowStatus(ex.Message, isError: true);
            }
        }
    }

    private async void OnItemPinClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: MemoryTipDto tip })
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.TogglePinAsync(tip), nameof(OnItemPinClick));
        }
    }

    private async void OnItemDeleteClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: MemoryTipDto tip })
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ConfirmAndDeleteTipAsync(tip), nameof(OnItemDeleteClick));
        }
    }

    private async Task ConfirmAndDeleteTipAsync(MemoryTipDto tip)
    {
        var confirmService = App.Current.Services.GetRequiredService<Controls.Shared.IConfirmDialogService>();
        var xamlRoot = Helpers.DialogHelper.ResolveXamlRoot(this.XamlRoot) ?? this.XamlRoot;
        bool confirmed = await confirmService.ShowConfirmAsync(
            xamlRoot,
            Loc.GetString("MemoryTips_DeleteConfirmTitle"),
            Loc.GetString("MemoryTips_DeleteConfirmMessage"),
            Loc.GetString("Action_Delete"),
            Loc.GetString("Action_Cancel"),
            isDanger: true);

        if (confirmed)
        {
            await ViewModel.DeleteTipAsync(tip);
        }
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.RefreshAsync(), nameof(BtnRefresh_Click));
    }

    private async void PageSizeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox cb && cb.SelectedItem is ComboBoxItem item && int.TryParse(item.Content?.ToString(), out var size))
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.ChangePageSizeAsync(size), nameof(PageSizeComboBox_SelectionChanged));
        }
    }

    private async void BtnSmartImport_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            var pasteBox = new TextBox
            {
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                Height = 200,
                PlaceholderText = Loc.GetString("SmartImport_PastePlaceholder")
            };

            var browseBtn = new Button { Content = Loc.GetString("SmartImport_BrowseFile") };
            browseBtn.Click += async (_, _) =>
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
                {
                    var picker = new Windows.Storage.Pickers.FileOpenPicker();
                    picker.FileTypeFilter.Add(".json");
                    picker.FileTypeFilter.Add(".csv");
                    picker.FileTypeFilter.Add(".txt");
                    picker.FileTypeFilter.Add(".tsv");
                    if (App.Current.MainWindow is not null)
                    {
                        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.Current.MainWindow);
                        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
                    }
                    var file = await picker.PickSingleFileAsync();
                    if (file is null) return;
                    var props = await file.GetBasicPropertiesAsync();
                    if (props.Size > 20 * 1024 * 1024) return;
                    pasteBox.Text = await Windows.Storage.FileIO.ReadTextAsync(file);
                }, nameof(BtnSmartImport_Click));
            };

            var sampleBtn = new Button { Content = Loc.GetString("SmartImport_ViewSample") };
            sampleBtn.Click += (_, _) => pasteBox.Text = ViewModel.GetSampleImportTemplate();

            var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            toolbar.Children.Add(browseBtn);
            toolbar.Children.Add(sampleBtn);

            var panel = new StackPanel { Spacing = 10, MinWidth = 460 };
            panel.Children.Add(toolbar);
            panel.Children.Add(pasteBox);

            var dialog = new ContentDialog
            {
                Title = Loc.GetString("MemoryTips_SmartImport"),
                Content = panel,
                PrimaryButtonText = Loc.GetString("Action_Import"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            var result = await dialog.ShowAsyncSafe(this.XamlRoot);
            if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(pasteBox.Text))
            {
                await ViewModel.ImportTipsSmartAsync(pasteBox.Text);
            }
        }, nameof(BtnSmartImport_Click));
    }

    private void OpenHelp_Click(object sender, RoutedEventArgs e)
    {
        App.Current.Services.GetService<INavigationService>()?.Navigate(typeof(Help.HelpPage), "MemoryTips");
    }
}
