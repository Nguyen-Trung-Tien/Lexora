using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Windows.Storage.Pickers;

namespace Lexora.Presentation.Views.Grammar;

public sealed partial class GrammarPage : Page, ILocalizableView, IThemeAwareView
{
    public GrammarViewModel ViewModel { get; }
    public Lexora.Presentation.Services.ILocalizationService Loc { get; }
    private readonly IToastNotificationService? _toastService;
    private readonly Action _noPracticeHandler;
    private readonly SizeChangedEventHandler _sizeChangedHandler;
    private readonly Windows.Foundation.TypedEventHandler<FrameworkElement, object> _themeChangedHandler;

    public GrammarPage()
    {
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        ViewModel = App.Current.Services.GetRequiredService<GrammarViewModel>();
        Loc = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.ILocalizationService>();
        _toastService = App.Current.Services.GetService<IToastNotificationService>();

        _noPracticeHandler = () => _toastService?.ShowWarning(Loc.GetString("Grammar_Practice_NoQuestions"));
        _sizeChangedHandler = (s, e) => UpdateResponsiveLayout(e.NewSize.Width);
        _themeChangedHandler = (s, e) => OnThemeChanged();

        InitializeComponent();

        AttachPageHandlers();

        Loaded += (s, e) =>
        {
            AttachPageHandlers();
            RegisterShortcuts();
            UpdateResponsiveLayout(ActualWidth);
        };

        Unloaded += (s, e) =>
        {
            ViewModel.NoPracticeQuestionsAvailable -= _noPracticeHandler;
            SizeChanged -= _sizeChangedHandler;
            ActualThemeChanged -= _themeChangedHandler;
            var sm = App.Current.Services.GetService<IShortcutManager>();
            sm?.UnregisterPageShortcuts(typeof(GrammarPage));
        };
    }

    private void AttachPageHandlers()
    {
        ViewModel.NoPracticeQuestionsAvailable -= _noPracticeHandler;
        ViewModel.NoPracticeQuestionsAvailable += _noPracticeHandler;
        SizeChanged -= _sizeChangedHandler;
        SizeChanged += _sizeChangedHandler;
        ActualThemeChanged -= _themeChangedHandler;
        ActualThemeChanged += _themeChangedHandler;
    }

    private void UpdateResponsiveLayout(double width)
    {
        if (GrammarMasterDetailGrid == null) return;

        if (GrammarMasterDetailGrid.ColumnDefinitions.Count >= 2)
        {
            if (width < 960)
            {
                GrammarMasterDetailGrid.ColumnDefinitions[0].Width = new GridLength(285, GridUnitType.Pixel);
            }
            else
            {
                GrammarMasterDetailGrid.ColumnDefinitions[0].Width = new GridLength(340, GridUnitType.Pixel);
            }
        }
    }

    public void OnLanguageChanged()
    {
        void UpdateUI()
        {
            ViewModel.UpdateLanguageState();
            Bindings.Update();
            UpdateSelectionModeUI();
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

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        OnLanguageChanged();
        OnThemeChanged();
        try
        {
            RegisterShortcuts();
            if (e.Parameter is string query && !string.IsNullOrWhiteSpace(query))
            {
                ViewModel.SearchQuery = query;
                GrammarSearchBox.SearchText = query;
                await ViewModel.InitializeAsync();
            }
            else if (ViewModel.Rules.Count == 0)
            {
                await ViewModel.InitializeAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GrammarPage] OnNavigatedTo error: {ex.Message}");
        }
    }
    private void RegisterShortcuts()
    {
        var sm = App.Current.Services.GetService<IShortcutManager>();
        if (sm == null) return;

        sm.RegisterPageShortcuts(typeof(GrammarPage), new[]
        {
            new ShortcutDefinition
            {
                Id = "Grammar.AddRule",
                Gesture = new ShortcutGesture(ShortcutKey.N, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(GrammarPage),
                DescriptionKey = "Grammar_TooltipAdd",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = true,
                AllowWhenDialogActive = false,
                ExecuteAsync = () =>
                {
                    AddRuleButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "Grammar.EditRule",
                Gesture = new ShortcutGesture(ShortcutKey.E, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(GrammarPage),
                DescriptionKey = "Grammar_TooltipEdit",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => ViewModel.SelectedRule != null && !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = () =>
                {
                    EditRuleButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "Grammar.DeleteRule",
                Gesture = new ShortcutGesture(ShortcutKey.Delete, ShortcutModifiers.None),
                SecondaryGesture = new ShortcutGesture(ShortcutKey.D, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(GrammarPage),
                DescriptionKey = "Grammar_DeleteRule",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => ViewModel.SelectedRule != null && !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = () =>
                {
                    DeleteRuleButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "Grammar.Practice",
                Gesture = new ShortcutGesture(ShortcutKey.P, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(GrammarPage),
                DescriptionKey = "Grammar_TooltipPractice",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => ViewModel.SelectedRule != null && !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = () =>
                {
                    PracticeButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            }
        });
    }
    private void OpenHelp_Click(object sender, RoutedEventArgs e)
    {
        App.Current.Services.GetService<INavigationService>()?.Navigate(typeof(Help.HelpPage), "Grammar");
    }
}
