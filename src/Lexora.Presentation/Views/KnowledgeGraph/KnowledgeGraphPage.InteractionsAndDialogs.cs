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

public sealed partial class KnowledgeGraphPage
{
    // Event Handlers
    private async void HeaderSearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            _headerSearchCts?.Cancel();
            var cts = new CancellationTokenSource();
            _headerSearchCts = cts;

            try
            {
                await Task.Delay(180, cts.Token);
                if (cts.IsCancellationRequested) return;

                await ViewModel.SearchSuggestionsAsync(sender.Text);
                if (!cts.IsCancellationRequested)
                {
                    sender.ItemsSource = ViewModel.SearchSuggestions;
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
            {
                // Ignore cancelled keystroke debounce
            }
        }
    }

    private async void HeaderSearchBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is WordDto word)
        {
            sender.Text = word.Term;
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadGraphAsync(word.Id), nameof(HeaderSearchBox_SuggestionChosen));
        }
    }

    private async void HeaderSearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            if (args.ChosenSuggestion is WordDto word)
            {
                await ViewModel.LoadGraphAsync(word.Id);
            }
            else if (!string.IsNullOrWhiteSpace(args.QueryText))
            {
                await ViewModel.LoadGraphForTermAsync(args.QueryText);
            }
        }, nameof(HeaderSearchBox_QuerySubmitted));
    }

    private async void CatalogSearchTextBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PerformSearchAsync(CatalogSearchTextBox.Text), nameof(CatalogSearchTextBox_KeyDown));
        }
    }

    private async void LevelFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string tag) return;

        ResetLevelFilterButtons();
        btn.Style = (Style)App.Current.Resources["AccentButtonStyle"];

        CefrLevel? level = tag switch
        {
            "A1" => CefrLevel.A1,
            "A2" => CefrLevel.A2,
            "B1" => CefrLevel.B1,
            "B2" => CefrLevel.B2,
            "C1" => CefrLevel.C1,
            "C2" => CefrLevel.C2,
            _ => null
        };

        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.FilterByLevelAsync(level), nameof(LevelFilter_Click));
    }

    private void ResetLevelFilterButtons()
    {
        var defaultStyle = (Style)App.Current.Resources["DefaultButtonStyle"];
        LevelFilterAllBtn.Style = defaultStyle;
        LevelFilterA1Btn.Style = defaultStyle;
        LevelFilterA2Btn.Style = defaultStyle;
        LevelFilterB1Btn.Style = defaultStyle;
        LevelFilterB2Btn.Style = defaultStyle;
        LevelFilterC1Btn.Style = defaultStyle;
        LevelFilterC2Btn.Style = defaultStyle;
    }

    private async void FilterTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string tag) return;

        ResetFilterTabButtons();
        btn.Style = (Style)App.Current.Resources["AccentButtonStyle"];

        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.FilterByCategoryAsync(tag);
            RenderGraphCanvas();
        }, nameof(FilterTab_Click));
    }

    private void ResetFilterTabButtons()
    {
        var defaultStyle = (Style)App.Current.Resources["DefaultButtonStyle"];
        TabAllBtn.Style = defaultStyle;
        TabSynBtn.Style = defaultStyle;
        TabAntBtn.Style = defaultStyle;
        TabFamBtn.Style = defaultStyle;
        TabColBtn.Style = defaultStyle;
        TabTopBtn.Style = defaultStyle;
    }

    private async void ConceptsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListView listView &&
            listView.SelectedItem is Lexora.Application.DTOs.KnowledgeGraphConceptSummaryDto concept)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadGraphAsync(concept.Id), nameof(ConceptsListView_SelectionChanged));
        }
    }

    private async void ConceptItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Guid wordId)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadGraphAsync(wordId), nameof(ConceptItem_Click));
        }
    }

    private async void RecommendItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Guid wordId)
        {
            BtnRecommendations.Flyout?.Hide();
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadGraphAsync(wordId), nameof(RecommendItem_Click));
        }
    }

    private async void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PreviousPageAsync(), nameof(PrevPage_Click));
    }

    private async void NextPage_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.NextPageAsync(), nameof(NextPage_Click));
    }

    private async void BtnHistoryBack_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.NavigateBackAsync(), nameof(BtnHistoryBack_Click));
    }

    private void BtnViewMode_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ToggleViewMode();
        Bindings.Update();
        if (ViewModel.IsVisualMapMode)
        {
            RenderGraphCanvas();
        }
    }

    private async void PlayAudioUs_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlayCenterPronunciationAsync("us"), nameof(PlayAudioUs_Click));
    }

    private async void PlayAudioUk_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlayCenterPronunciationAsync("uk"), nameof(PlayAudioUk_Click));
    }

    private async void PlaySelectedAudio_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlaySelectedPronunciationAsync("us"), nameof(PlaySelectedAudio_Click));
    }

    private async void PlayNodeItemAudio_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            if (btn.Tag is string term)
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlayTermPronunciationAsync(term, "us"), nameof(PlayNodeItemAudio_Click));
            }
            else if (btn.Tag is GraphNodeDto node)
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlayTermPronunciationAsync(node.Term, "us"), nameof(PlayNodeItemAudio_Click));
            }
        }
    }

    private void CardItem_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is GraphNodeDto node)
        {
            ViewModel.SelectNode(node);
        }
    }

    private void ViewInVocab_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.NavigateToVocabulary();
    }

    private async void PivotToNode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            if (btn.Tag is Guid targetId)
            {
                var term = ViewModel.ActiveGraph?.ConnectedNodes?.FirstOrDefault(n => n.Id == targetId)?.Term;
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PivotToNodeInternalAsync(targetId, term), nameof(PivotToNode_Click));
            }
            else if (btn.Tag is GraphNodeDto node)
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PivotToNodeInternalAsync(node.Id, node.Term), nameof(PivotToNode_Click));
            }
        }
    }

    private async void PivotSelectedNode_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedNode != null)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PivotToNodeInternalAsync(ViewModel.SelectedNode.Id, ViewModel.SelectedNode.Term), nameof(PivotSelectedNode_Click));
        }
    }

    private void InspectNode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is GraphNodeDto node)
        {
            ViewModel.SelectNode(node);
        }
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ZoomIn();
        RenderGraphCanvas();
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ZoomOut();
        RenderGraphCanvas();
    }

    private void ResetZoom_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ResetZoom();
        RenderGraphCanvas();
    }

    private void CopySelectedTerm_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.CopySelectedTerm();
    }

    private void CopySelectedMeaning_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.CopySelectedMeaning();
    }

    private void ViewSelectedInVocab_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedNode != null)
        {
            ViewModel.NavigateToVocabulary(ViewModel.SelectedNode.Id);
        }
    }

    private async void BtnSmartImport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new KnowledgeGraphImportDialog
            {
                XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot
            };

            await dialog.ShowAsyncSafe();
            if (dialog.WasCommitted)
            {
                await ViewModel.LoadCatalogPageAsync(ViewModel.CurrentPage);
                if (ViewModel.CurrentCenterWordId.HasValue)
                {
                    await ViewModel.LoadGraphAsync(ViewModel.CurrentCenterWordId.Value, addToHistory: false);
                }
                RenderGraphCanvas();
            }
        }
        catch (Exception ex)
        {
            App.LogCrash("KnowledgeGraphPage.BtnSmartImport_Click", ex);
        }
    }

    private async void ExportJson_Click(object sender, RoutedEventArgs e) => await ExportToFileAsync("json");
    private async void ExportCsv_Click(object sender, RoutedEventArgs e) => await ExportToFileAsync("csv");
    private async void ExportMarkdown_Click(object sender, RoutedEventArgs e) => await ExportToFileAsync("md");

    private async Task ExportToFileAsync(string format)
    {
        try
        {
            var content = await ViewModel.ExportAsync(format);
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = $"Lexora_SemanticGraph_{DateTime.Now:yyyyMMdd}"
            };

            var ext = format switch
            {
                "csv" => ".csv",
                "md" or "markdown" => ".md",
                _ => ".json"
            };
            picker.FileTypeChoices.Add($"Knowledge Graph Export ({ext})", [ext]);

            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.Current.MainWindow);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

            var file = await picker.PickSaveFileAsync();
            if (file != null)
            {
                await Windows.Storage.FileIO.WriteTextAsync(file, content);
                _toastService?.ShowSuccess(string.Format(Loc.GetString("KnowledgeGraph_ExportSuccess"), file.Name));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[KnowledgeGraphPage] ExportToFileAsync error: {ex.Message}");
            _toastService?.ShowError(ex.Message);
        }
    }
}
