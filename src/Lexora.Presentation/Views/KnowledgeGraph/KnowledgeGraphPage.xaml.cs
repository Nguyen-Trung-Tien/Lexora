using System.ComponentModel;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.Storage.Pickers;

namespace Lexora.Presentation.Views.KnowledgeGraph;

public sealed partial class KnowledgeGraphPage : Page, ILocalizableView, IThemeAwareView
{
    public KnowledgeGraphViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IToastNotificationService? _toastService;
    private CancellationTokenSource? _headerSearchCts;
    private string? _pendingConnectedAnimationKey;

    public KnowledgeGraphPage()
        : this(
            App.Current.Services.GetRequiredService<KnowledgeGraphViewModel>(),
            App.Current.Services.GetRequiredService<ILocalizationService>(),
            App.Current.Services.GetService<IToastNotificationService>())
    {
    }

    public KnowledgeGraphPage(
        KnowledgeGraphViewModel viewModel,
        ILocalizationService loc,
        IToastNotificationService? toastService = null)
    {
        ViewModel = viewModel;
        Loc = loc;
        _toastService = toastService;

        this.InitializeComponent();

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;

        ActualThemeChanged += Page_ActualThemeChanged;
        Loaded += Page_Loaded;
        Unloaded += Page_Unloaded;
    }

    private void Page_ActualThemeChanged(FrameworkElement sender, object args)
    {
        RenderGraphCanvas();
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!ViewModel.HasActiveGraph)
            {
                await ViewModel.InitializeAsync();
                RenderGraphCanvas();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[KnowledgeGraphPage] Page_Loaded error: {ex.Message}");
        }
    }

    private void Page_Unloaded(object sender, RoutedEventArgs e)
    {
        ActualThemeChanged -= Page_ActualThemeChanged;
        Loaded -= Page_Loaded;
        Unloaded -= Page_Unloaded;
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        _headerSearchCts?.Cancel();
        _headerSearchCts?.Dispose();
        (ViewModel as IDisposable)?.Dispose();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        try
        {
            var animService = ConnectedAnimationService.GetForCurrentView();
            if (animService.GetAnimation("vocabToGraphTransition") != null)
            {
                _pendingConnectedAnimationKey = "vocabToGraphTransition";
            }
            else if (animService.GetAnimation("graphNodeTransition") != null)
            {
                _pendingConnectedAnimationKey = "graphNodeTransition";
            }

            if (e.Parameter is Guid wordId && wordId != Guid.Empty)
            {
                await ViewModel.InitializeAsync(wordId);
                RenderGraphCanvas();
            }
            else if (e.Parameter is string term && !string.IsNullOrWhiteSpace(term))
            {
                await ViewModel.LoadGraphForTermAsync(term);
                RenderGraphCanvas();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[KnowledgeGraphPage] OnNavigatedTo error: {ex.Message}");
        }
    }

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var isCompact = e.NewSize.Width < 1360;
        var btnTextVisibility = isCompact ? Visibility.Collapsed : Visibility.Visible;

        if (BtnRecommendationsText != null) BtnRecommendationsText.Visibility = btnTextVisibility;
        if (BtnSmartImportText != null) BtnSmartImportText.Visibility = btnTextVisibility;
        if (BtnExportText != null) BtnExportText.Visibility = btnTextVisibility;
        if (BtnViewModeText != null) BtnViewModeText.Visibility = btnTextVisibility;
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel.ActiveGraph) ||
            e.PropertyName == nameof(ViewModel.FilteredConnectedNodes) ||
            e.PropertyName == nameof(ViewModel.SelectedCategoryFilter) ||
            e.PropertyName == nameof(ViewModel.SelectedNode) ||
            e.PropertyName == nameof(ViewModel.HasSelectedNode) ||
            e.PropertyName == nameof(ViewModel.IsVisualMapMode))
        {
            void UpdateGraph()
            {
                Bindings.Update();
                RenderGraphCanvas();
            }

            if (DispatcherQueue == null || DispatcherQueue.HasThreadAccess)
            {
                UpdateGraph();
            }
            else
            {
                DispatcherQueue.TryEnqueue(UpdateGraph);
            }
        }
    }

    public void OnLanguageChanged()
    {
        void UpdateUI()
        {
            ViewModel.UpdateLocalizedTexts();
            Bindings.Update();
            RenderGraphCanvas();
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
        void UpdateUI()
        {
            Bindings.Update();
            RenderGraphCanvas();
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
    private void OpenHelp_Click(object sender, RoutedEventArgs e)
    {
        App.Current.Services.GetService<INavigationService>()?.Navigate(typeof(Help.HelpPage), "KnowledgeGraph");
    }
}
