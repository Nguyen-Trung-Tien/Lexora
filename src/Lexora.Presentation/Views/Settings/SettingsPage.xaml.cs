using Lexora.Application.DTOs;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace Lexora.Presentation.Views.Settings;

public sealed partial class SettingsPage : Page, ILocalizableView, IThemeAwareView
{
    public SettingsViewModel ViewModel { get; }
    public Lexora.Presentation.Services.ILocalizationService Loc { get; }
    private readonly INavigationService _navigationService;
    private bool _isBackupOrRestoreInProgress;
    private bool _isInitialized;
    private readonly Windows.Foundation.TypedEventHandler<FrameworkElement, object> _themeChangedHandler;
    private readonly System.ComponentModel.PropertyChangedEventHandler _viewModelPropChangedHandler;
    private readonly EventHandler<UpdateInfo> _updateFoundHandler;

    public SettingsPage()
    {
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        ViewModel = App.Current.Services.GetRequiredService<SettingsViewModel>();
        Loc = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.ILocalizationService>();
        _navigationService = App.Current.Services.GetRequiredService<INavigationService>();

        InitializeComponent();

        _themeChangedHandler = (s, e) => OnThemeChanged();
        _viewModelPropChangedHandler = (s, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.SelectedThemeIndex))
            {
                DispatcherQueue.TryEnqueue(UpdateThemeButtons);
            }
            else if (e.PropertyName == nameof(ViewModel.SelectedAlgorithmIndex) || e.PropertyName == nameof(ViewModel.SpacedRepetitionAlgorithm))
            {
                DispatcherQueue.TryEnqueue(UpdateAlgorithmButtons);
            }
            else if (e.PropertyName == nameof(ViewModel.SelectedRetentionIndex))
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    if (TargetRetentionCombo.SelectedIndex != ViewModel.SelectedRetentionIndex)
                    {
                        TargetRetentionCombo.SelectedIndex = ViewModel.SelectedRetentionIndex;
                    }
                });
            }
            else if (e.PropertyName == nameof(ViewModel.AvailableUpdate))
            {
                DispatcherQueue.TryEnqueue(UpdateInlineReleaseNotes);
            }
        };
        _updateFoundHandler = async (s, updateInfo) =>
        {
            await SafeEventHelper.ExecuteSafeAsync(() => ShowUpdateDetailsDialogAsync(updateInfo), nameof(SettingsPage));
        };

        AttachPageHandlers();
        Unloaded += SettingsPage_Unloaded;
    }

    private void AttachPageHandlers()
    {
        ActualThemeChanged -= _themeChangedHandler;
        ActualThemeChanged += _themeChangedHandler;
        ViewModel.PropertyChanged -= _viewModelPropChangedHandler;
        ViewModel.PropertyChanged += _viewModelPropChangedHandler;
        ViewModel.UpdateFound -= _updateFoundHandler;
        ViewModel.UpdateFound += _updateFoundHandler;
    }

    private void SettingsPage_Unloaded(object sender, RoutedEventArgs e)
    {
        ActualThemeChanged -= _themeChangedHandler;
        ViewModel.PropertyChanged -= _viewModelPropChangedHandler;
        ViewModel.UpdateFound -= _updateFoundHandler;
    }

    public void OnLanguageChanged()
    {
        void UpdateUI()
        {
            UpdateLanguageButtons();
            UpdateThemeButtons();
            UpdateAccentButtons();
            UpdateAlgorithmButtons();
            UpdateInlineReleaseNotes();
            ViewModel.UpdateLanguageState();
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
            UpdateLanguageButtons();
            UpdateThemeButtons();
            UpdateAccentButtons();
            UpdateAlgorithmButtons();
            UpdateInlineReleaseNotes();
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

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        OnLanguageChanged();
        OnThemeChanged();
    }

    private async void SettingsPage_Loaded(object sender, RoutedEventArgs e)
    {
        AttachPageHandlers();
        try
        {
            if (!_isInitialized)
            {
                await ViewModel.InitializeAsync();
                _isInitialized = true;
            }
            UpdateLanguageButtons();
            UpdateThemeButtons();
            UpdateAccentButtons();
            UpdateAlgorithmButtons();
            UpdateInlineReleaseNotes();

            SpeechRateCombo.SelectedIndex = ViewModel.SpeechRate switch
            {
                <= 0.8 => 0,
                <= 1.1 => 1,
                <= 1.35 => 2,
                _ => 3
            };

            TargetRetentionCombo.SelectedIndex = ViewModel.SelectedRetentionIndex;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] Loaded error: {ex.Message}");
        }
    }

    private Microsoft.UI.Xaml.Media.Brush? GetThemeBrush(string key)
    {
        return Services.ThemeResourceHelper.GetThemeBrush(this, key);
    }

    private void UpdateLanguageButtons()
    {
        bool isVi = Loc.CurrentLanguage == "vi-VN";
        var cardBg = GetThemeBrush("CardBackgroundFillColorDefaultBrush");
        var cardStroke = GetThemeBrush("CardStrokeColorDefaultBrush");
        var accentText = GetThemeBrush("AccentTextFillColorPrimaryBrush");
        var subtleText = GetThemeBrush("TextFillColorSecondaryBrush");
        var transparent = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);

        void ApplyLangBtn(Button btn, TextBlock text, FontIcon check, bool isActive)
        {
            btn.Style = null;
            if (isActive)
            {
                if (cardBg != null) btn.Background = cardBg;
                if (cardStroke != null) btn.BorderBrush = cardStroke;
                btn.BorderThickness = new Thickness(1);
                if (accentText != null) text.Foreground = accentText;
                btn.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
                check.Visibility = Visibility.Visible;
            }
            else
            {
                btn.Background = transparent;
                btn.BorderThickness = new Thickness(0);
                if (subtleText != null) text.Foreground = subtleText;
                btn.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
                check.Visibility = Visibility.Collapsed;
            }
        }

        ApplyLangBtn(LangViButton, TextLangVi, CheckLangVi, isVi);
        ApplyLangBtn(LangEnButton, TextLangEn, CheckLangEn, !isVi);
    }

    private void UpdateAccentButtons()
    {
        bool isUk = ViewModel.PreferredAccent.Equals("uk", StringComparison.OrdinalIgnoreCase);
        var cardBg = GetThemeBrush("CardBackgroundFillColorDefaultBrush");
        var cardStroke = GetThemeBrush("CardStrokeColorDefaultBrush");
        var accentText = GetThemeBrush("AccentTextFillColorPrimaryBrush");
        var subtleText = GetThemeBrush("TextFillColorSecondaryBrush");
        var transparent = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);

        void ApplyAccentBtn(Button btn, TextBlock text, FontIcon check, bool isActive)
        {
            btn.Style = null;
            if (isActive)
            {
                if (cardBg != null) btn.Background = cardBg;
                if (cardStroke != null) btn.BorderBrush = cardStroke;
                btn.BorderThickness = new Thickness(1);
                if (accentText != null) text.Foreground = accentText;
                btn.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
                check.Visibility = Visibility.Visible;
            }
            else
            {
                btn.Background = transparent;
                btn.BorderThickness = new Thickness(0);
                if (subtleText != null) text.Foreground = subtleText;
                btn.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
                check.Visibility = Visibility.Collapsed;
            }
        }

        ApplyAccentBtn(AccentUkButton, TextAccentUk, CheckAccentUk, isUk);
        ApplyAccentBtn(AccentUsButton, TextAccentUs, CheckAccentUs, !isUk);
    }
    private void ThemeSystemButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ChangeTheme(0);
        UpdateThemeButtons();
    }

    private void ThemeLightButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ChangeTheme(1);
        UpdateThemeButtons();
    }

    private void ThemeDarkButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ChangeTheme(2);
        UpdateThemeButtons();
    }

    private void UpdateThemeButtons()
    {
        int index = ViewModel.SelectedThemeIndex;
        var selectedBorder = GetThemeBrush("LexoraThemeCardSelectedBorderBrush") ?? GetThemeBrush("AccentFillColorDefaultBrush");
        var defaultBorder = GetThemeBrush("CardStrokeColorDefaultBrush");
        var cardBg = GetThemeBrush("CardBackgroundFillColorDefaultBrush");
        var subtleBg = GetThemeBrush("SubtleFillColorSecondaryBrush");

        void ApplyThemeBtn(Button btn, Border check, bool isSelected)
        {
            if (isSelected)
            {
                if (selectedBorder != null) btn.BorderBrush = selectedBorder;
                if (cardBg != null) btn.Background = cardBg;
                btn.BorderThickness = new Thickness(2);
                check.Visibility = Visibility.Visible;
            }
            else
            {
                if (defaultBorder != null) btn.BorderBrush = defaultBorder;
                if (subtleBg != null) btn.Background = subtleBg;
                btn.BorderThickness = new Thickness(1);
                check.Visibility = Visibility.Collapsed;
            }
        }

        if (ThemeSystemButton != null && ThemeSystemCheck != null) ApplyThemeBtn(ThemeSystemButton, ThemeSystemCheck, index == 0);
        if (ThemeLightButton != null && ThemeLightCheck != null) ApplyThemeBtn(ThemeLightButton, ThemeLightCheck, index == 1);
        if (ThemeDarkButton != null && ThemeDarkCheck != null) ApplyThemeBtn(ThemeDarkButton, ThemeDarkCheck, index == 2);
    }

    private void SettingsSelectorBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        if (PanelAppearance == null || PanelStudy == null || PanelDataUpdates == null || PanelHelpAbout == null)
        {
            return;
        }

        var tag = (sender.SelectedItem as SelectorBarItem)?.Tag?.ToString() ?? "Appearance";

        PanelAppearance.Visibility = tag == "Appearance" ? Visibility.Visible : Visibility.Collapsed;
        PanelStudy.Visibility = tag == "Study" ? Visibility.Visible : Visibility.Collapsed;
        PanelDataUpdates.Visibility = tag == "DataUpdates" ? Visibility.Visible : Visibility.Collapsed;
        PanelHelpAbout.Visibility = tag == "HelpAbout" ? Visibility.Visible : Visibility.Collapsed;

        FrameworkElement activePanel = tag switch
        {
            "Study" => PanelStudy,
            "DataUpdates" => PanelDataUpdates,
            "HelpAbout" => PanelHelpAbout,
            _ => PanelAppearance
        };
        AnimationHelper.PlayEntranceFadeSlide(activePanel, 10f, 190);
    }

    private void LangViButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ChangeLanguage("vi-VN");
        OnLanguageChanged();
    }

    private void LangEnButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ChangeLanguage("en-US");
        OnLanguageChanged();
    }

    private async void AutoPlayToggle_Toggled(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is ToggleSwitch ts)
            {
                await ViewModel.SetAutoPlayAudioAsync(ts.IsOn);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] AutoPlay error: {ex.Message}");
        }
    }

    private async void ReminderToggle_Toggled(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is ToggleSwitch ts)
            {
                await ViewModel.SetReviewReminderAsync(ts.IsOn);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] Reminder error: {ex.Message}");
        }
    }

    private async void RefreshStatsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.LoadDatabaseStatsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] RefreshStats error: {ex.Message}");
        }
    }
    private void SettingsHelpButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsHelpTeachingTip.IsOpen = true;
    }

    private void OpenFullGuide_Click(object sender, RoutedEventArgs e)
    {
        SettingsHelpTeachingTip.IsOpen = false;
        var tag = (sender as FrameworkElement)?.Tag?.ToString() ?? "BackupAndSettings";
        _navigationService.Navigate(typeof(HelpPage), tag);
    }
}
