using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Windows.Storage.Pickers;

namespace Lexora.Presentation.Views.Vocabulary;

public sealed partial class VocabularyPage : Page, ILocalizableView, IThemeAwareView
{
    public VocabularyViewModel ViewModel { get; }
    public Lexora.Presentation.Services.ILocalizationService Loc { get; }
    private bool _isInitializing = true;
    private readonly IToastNotificationService? _toastService;
    private readonly INavigationService _navigationService;

    public VocabularyPage()
    {
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        ViewModel = App.Current.Services.GetRequiredService<VocabularyViewModel>();
        Loc = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.ILocalizationService>();
        _toastService = App.Current.Services.GetService<IToastNotificationService>();
        _navigationService = App.Current.Services.GetRequiredService<INavigationService>();
        _isInitializing = true;

        InitializeComponent();

        PopulateFilterCombos();

        Unloaded += (s, e) =>
        {
            _searchDebounceTimer?.Stop();
            ViewModel.PropertyChanged -= ViewModel_StatusPropertyChanged;
            var sm = App.Current.Services.GetService<IShortcutManager>();
            sm?.UnregisterPageShortcuts(typeof(VocabularyPage));
        };

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounceTimer.Tick += async (s, e) =>
        {
            try
            {
                _searchDebounceTimer.Stop();
                var currentQuery = SearchBox?.Text ?? string.Empty;
                await UpdateSearchSuggestionsAsync(currentQuery);
                await ViewModel.LoadWordsAsync();
                ViewModel.ApplyUnitFilter();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[VocabularyPage] SearchDebounce error: {ex.Message}");
            }
        };

        Loaded += async (s, e) =>
        {
            try
            {
                ViewModel.PropertyChanged -= ViewModel_StatusPropertyChanged;
                ViewModel.PropertyChanged += ViewModel_StatusPropertyChanged;
                RegisterShortcuts();

                if (ViewModel.Words.Count == 0)
                {
                    _isInitializing = true;
                    await ViewModel.InitializeAsync();
                    PopulateTopicFilterCombo();
                }
                UpdateViewModeButtons();
                UpdateResponsiveLayout(ActualWidth);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[VocabularyPage] Loaded error: {ex.Message}");
            }
            finally
            {
                _isInitializing = false;
            }
        };

        SizeChanged += (s, e) => UpdateResponsiveLayout(e.NewSize.Width);

        ActualThemeChanged += (s, e) => OnThemeChanged();
    }

    private void ViewModel_StatusPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ViewModel.StatusMessage)) return;

        DispatcherQueue?.TryEnqueue(() =>
        {
            if (StatusInfoBar == null) return;
            var msg = ViewModel.StatusMessage;
            StatusInfoBar.IsOpen = !string.IsNullOrWhiteSpace(msg);
            StatusInfoBar.Severity = (!string.IsNullOrWhiteSpace(msg) &&
                (msg.Contains("error", StringComparison.OrdinalIgnoreCase)
                 || msg.Contains("lỗi", StringComparison.OrdinalIgnoreCase)
                 || msg.Contains("fail", StringComparison.OrdinalIgnoreCase)))
                ? InfoBarSeverity.Error
                : InfoBarSeverity.Informational;
        });
    }

    private void StatusInfoBar_Closed(InfoBar sender, InfoBarClosedEventArgs args)
    {
        ViewModel.StatusMessage = string.Empty;
    }

    private void UpdateResponsiveLayout(double width)
    {
        if (TopCommandBarGrid == null || WordMasterDetailGrid == null || ViewModeContainer == null || SearchBox == null || ActionControlsScrollViewer == null) return;

        if (width < 960)
        {
            if (TopCommandBarGrid.RowDefinitions.Count == 0)
            {
                TopCommandBarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                TopCommandBarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                TopCommandBarGrid.RowSpacing = 8;
            }

            Grid.SetRow(ViewModeContainer, 0);
            Grid.SetColumn(ViewModeContainer, 0);
            Grid.SetRow(SearchBox, 0);
            Grid.SetColumn(SearchBox, 1);
            Grid.SetColumnSpan(SearchBox, 1);

            Grid.SetRow(ActionControlsScrollViewer, 1);
            Grid.SetColumn(ActionControlsScrollViewer, 0);
            Grid.SetColumnSpan(ActionControlsScrollViewer, 3);

            if (WordMasterDetailGrid.ColumnDefinitions.Count >= 2)
            {
                WordMasterDetailGrid.ColumnDefinitions[0].Width = new GridLength(285, GridUnitType.Pixel);
            }
        }
        else
        {
            if (TopCommandBarGrid.RowDefinitions.Count > 0)
            {
                TopCommandBarGrid.RowDefinitions.Clear();
                TopCommandBarGrid.RowSpacing = 0;
            }

            Grid.SetRow(ViewModeContainer, 0);
            Grid.SetColumn(ViewModeContainer, 0);
            Grid.SetRow(SearchBox, 0);
            Grid.SetColumn(SearchBox, 1);
            Grid.SetColumnSpan(SearchBox, 1);

            Grid.SetRow(ActionControlsScrollViewer, 0);
            Grid.SetColumn(ActionControlsScrollViewer, 2);
            Grid.SetColumnSpan(ActionControlsScrollViewer, 1);

            if (WordMasterDetailGrid.ColumnDefinitions.Count >= 2)
            {
                WordMasterDetailGrid.ColumnDefinitions[0].Width = new GridLength(340, GridUnitType.Pixel);
            }
        }
    }

    public void OnLanguageChanged()
    {
        void UpdateUI()
        {
            var wasInit = _isInitializing;
            _isInitializing = true;
            PopulateFilterCombos();
            PopulateTopicFilterCombo();
            _isInitializing = wasInit;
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
            UpdateViewModeButtons();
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
    private readonly DispatcherTimer _searchDebounceTimer;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        OnLanguageChanged();
        OnThemeChanged();
        try
        {
            RegisterShortcuts();
            if (e.Parameter is Guid wordId && wordId != Guid.Empty)
            {
                await ViewModel.SelectWordByIdAsync(wordId);
                if (ViewModel.SelectedWord != null)
                {
                    WordsListView.ScrollIntoView(ViewModel.SelectedWord);
                }
            }
            else if (e.Parameter is string query && !string.IsNullOrWhiteSpace(query))
            {
                SearchBox.Text = query;
                ViewModel.SearchTerm = query;
                await ViewModel.LoadWordsAsync();
                ViewModel.ApplyUnitFilter();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] OnNavigatedTo error: {ex.Message}");
        }
    }

    private void ShowNotification(InfoBarSeverity severity, string title, string message, int autoCloseMs = 4500)
    {
        var toastService = _toastService ?? App.Current?.Services?.GetService<IToastNotificationService>();
        if (toastService != null)
        {
            var type = severity switch
            {
                InfoBarSeverity.Success => ToastType.Success,
                InfoBarSeverity.Error => ToastType.Error,
                InfoBarSeverity.Warning => ToastType.Warning,
                _ => ToastType.Information
            };
            toastService.Show(type, message, title, autoCloseMs);
        }
    }
    private void RegisterShortcuts()
    {
        var sm = App.Current.Services.GetService<IShortcutManager>();
        if (sm == null) return;

        sm.RegisterPageShortcuts(typeof(VocabularyPage), new[]
        {
            new ShortcutDefinition
            {
                Id = "Vocab.AddWord",
                Gesture = new ShortcutGesture(ShortcutKey.N, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_TooltipAddWord",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = true,
                AllowWhenDialogActive = false,
                ExecuteAsync = () =>
                {
                    AddWordButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "Vocab.EditWord",
                Gesture = new ShortcutGesture(ShortcutKey.E, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_TooltipEditWord",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => ViewModel.SelectedWord != null && !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = () =>
                {
                    EditWordButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "Vocab.DeleteWord",
                Gesture = new ShortcutGesture(ShortcutKey.Delete, ShortcutModifiers.None),
                SecondaryGesture = new ShortcutGesture(ShortcutKey.D, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_TooltipDeleteWord",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => ViewModel.SelectedWord != null && !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = () =>
                {
                    DeleteWordButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "Vocab.Refresh",
                Gesture = new ShortcutGesture(ShortcutKey.F5, ShortcutModifiers.None),
                SecondaryGesture = new ShortcutGesture(ShortcutKey.R, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_SearchPlaceholder",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => !ViewModel.IsLoading && !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = async () =>
                {
                    await ViewModel.LoadWordsAsync();
                }
            },
            new ShortcutDefinition
            {
                Id = "Vocab.SmartImport",
                Gesture = new ShortcutGesture(ShortcutKey.I, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_SmartImport",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = () =>
                {
                    SmartImport_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            }
        });
    }
    private Microsoft.UI.Xaml.Media.Brush? GetThemeBrush(string key)
    {
        return Services.ThemeResourceHelper.GetThemeBrush(this, key);
    }

    private void UpdateViewModeButtons()
    {
        var cardBg = GetThemeBrush("CardBackgroundFillColorDefaultBrush");
        var cardStroke = GetThemeBrush("CardStrokeColorDefaultBrush");
        var accentText = GetThemeBrush("AccentTextFillColorPrimaryBrush");
        var secondaryText = GetThemeBrush("TextFillColorSecondaryBrush");
        var transparent = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);

        void ApplySegment(Button btn, bool isActive)
        {
            btn.Style = null;
            if (isActive)
            {
                if (cardBg != null) btn.Background = cardBg;
                if (cardStroke != null) btn.BorderBrush = cardStroke;
                btn.BorderThickness = new Thickness(1);
                if (accentText != null) btn.Foreground = accentText;
            }
            else
            {
                btn.Background = transparent;
                btn.BorderThickness = new Thickness(0);
                if (secondaryText != null) btn.Foreground = secondaryText;
            }
        }

        ApplySegment(BtnViewList, !ViewModel.IsUnitViewMode);
        ApplySegment(BtnViewUnits, ViewModel.IsUnitViewMode);
    }
    private void VocabHelpButton_Click(object sender, RoutedEventArgs e)
    {
        VocabHelpTeachingTip.IsOpen = true;
    }

    private void OpenFullGuide_Click(object sender, RoutedEventArgs e)
    {
        VocabHelpTeachingTip.IsOpen = false;
        var tag = (sender as FrameworkElement)?.Tag?.ToString() ?? "Vocabulary";
        _navigationService.Navigate(typeof(HelpPage), tag);
    }
}
