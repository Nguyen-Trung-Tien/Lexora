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

public sealed partial class VocabularyPage
{
    private void WordsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ViewModel.IsSelectionMode &&
            e.AddedItems.Count > 0 &&
            SelectedWordHeaderText is { IsLoaded: true } &&
            WordsListView.ContainerFromItem(e.AddedItems[0]) is UIElement sourceContainer)
        {
            try
            {
                var anim = ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("vocabSelectionTransition", sourceContainer);
                if (!anim.TryStart(SelectedWordHeaderText))
                {
                    anim.Cancel();
                }
            }
            catch
            {
                // Ignore transient animation errors when detail header is not yet measured
            }
        }

        if (!ViewModel.IsSelectionMode)
        {
            return;
        }

        ViewModel.SelectedWordIds.Clear();
        foreach (var item in WordsListView.SelectedItems)
        {
            if (item is WordDto word)
            {
                ViewModel.SelectedWordIds.Add(word.Id);
            }
        }

        // Preserve and update detail pane: display newly clicked/selected word
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is WordDto newlySelectedWord)
        {
            ViewModel.SelectedWord = newlySelectedWord;
        }
        else if (WordsListView.SelectedItems.Count > 0 && WordsListView.SelectedItems[^1] is WordDto lastWord)
        {
            ViewModel.SelectedWord = lastWord;
        }

        UpdateDeleteSelectedButtonText();
    }
    private async void PlayUkAudio_Click(object sender, RoutedEventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (BtnPlayUk != null) BtnPlayUk.IsEnabled = false;
            if (IconPlayUk != null) IconPlayUk.Glyph = "\uE995";
        });
        try
        {
            await ViewModel.PlayPronunciationAsync("uk");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] PlayUkAudio error: {ex.Message}");
        }
        finally
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (IconPlayUk != null) IconPlayUk.Glyph = "\uE768";
                if (BtnPlayUk != null) BtnPlayUk.IsEnabled = true;
            });
        }
    }

    private async void PlayUsAudio_Click(object sender, RoutedEventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (BtnPlayUs != null) BtnPlayUs.IsEnabled = false;
            if (IconPlayUs != null) IconPlayUs.Glyph = "\uE995";
        });
        try
        {
            await ViewModel.PlayPronunciationAsync("us");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] PlayUsAudio error: {ex.Message}");
        }
        finally
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (IconPlayUs != null) IconPlayUs.Glyph = "\uE768";
                if (BtnPlayUs != null) BtnPlayUs.IsEnabled = true;
            });
        }
    }

    private void OpenKnowledgeGraph_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;
        try
        {
            if (SelectedWordHeaderText is { IsLoaded: true })
            {
                ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("vocabToGraphTransition", SelectedWordHeaderText);
            }
            _navigationService.Navigate(typeof(KnowledgeGraphPage), ViewModel.SelectedWord.Id);
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private async void OpenKnowledgeGraphPopup_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;
        try
        {
            var graphService = App.GetScopeProviderFor(ViewModel).GetRequiredService<Lexora.Application.Interfaces.IVocabularyKnowledgeGraphService>();
            var audioService = App.Current.Services.GetService<IAudioPlayerService>();
            var dialog = new KnowledgeGraphDialog(ViewModel.SelectedWord.Id, graphService, Loc, audioService)
            {
                XamlRoot = this.XamlRoot
            };
            await dialog.ShowAsyncSafe(this.XamlRoot);
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private void ViewRelatedHomophones_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.RelatedHomophoneGroup == null) return;
        try
        {
            _navigationService.Navigate(typeof(HomophonesPage), ViewModel.RelatedHomophoneGroup.Title);
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private async void OpenListeningLab_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await DispatcherQueue.EnsureOnUIThreadAsync();
            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
            var labService = App.GetScopeProviderFor(ViewModel).GetRequiredService<Lexora.Application.Interfaces.IPronunciationListeningLabService>();
            var audioService = App.Current.Services.GetService<IAudioPlayerService>();
            var dialog = new ListeningLabDialog(labService, Loc, audioService)
            {
                XamlRoot = xamlRoot
            };
            await dialog.ShowAsyncSafe(xamlRoot);
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private async void QuickListenButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is Button btn && btn.DataContext is WordDto w)
            {
                var audioService = App.Current.Services.GetRequiredService<IAudioPlayerService>();
                var prefsService = App.Current.Services.GetRequiredService<IUserPreferencesService>();
                var accent = prefsService.GetPreferences().PreferredAccent ?? "uk";
                await audioService.PlayPronunciationAsync(w.Term, accent);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] QuickListen error: {ex.Message}");
        }
    }

    private async void RememberedButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;
        try
        {
            if (sender is Button btn) btn.IsEnabled = false;
            await ViewModel.MarkWordStatusAsync(remembered: true);
            _toastService?.ShowSuccess(Loc.GetString("Vocab_MarkRemembered"));
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Vocab_ErrorMarkStatus"));
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ErrorMarkStatus"), ex.Message);
        }
        finally
        {
            if (sender is Button btn2) btn2.IsEnabled = true;
        }
    }

    private async void NotRememberedButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;
        try
        {
            if (sender is Button btn) btn.IsEnabled = false;
            await ViewModel.MarkWordStatusAsync(remembered: false);
            _toastService?.ShowInfo(Loc.GetString("Vocab_MarkNotRemembered"));
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Vocab_ErrorMarkStatus"));
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ErrorMarkStatus"), ex.Message);
        }
        finally
        {
            if (sender is Button btn2) btn2.IsEnabled = true;
        }
    }
    private void TestThisWordButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord != null)
        {
            var navService = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.INavigationService>();
            navService.Navigate(typeof(TestPage), new[] { ViewModel.SelectedWord.Id });
        }
    }

    private void ReviewThisWordButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord != null)
        {
            var navService = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.INavigationService>();
            navService.Navigate(typeof(ReviewPage), new[] { ViewModel.SelectedWord.Id });
        }
    }

    private async void MoveToStorageButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord != null)
        {
            var btn = sender as Button;
            if (btn != null) btn.IsEnabled = false;

            try
            {
                var storageService = App.GetScopeProviderFor(ViewModel).GetRequiredService<ILearningStorageService>();
                await storageService.MoveWordToStorageAsync(ViewModel.SelectedWord.Id, StorageAdditionReason.Manual);
                
                string toastMsg = string.Format(Loc.GetString("Storage_Toast_Added"), ViewModel.SelectedWord.Term);
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Nav_LearningStorage"), toastMsg);
                _toastService?.ShowSuccess(toastMsg, Loc.GetString("Nav_LearningStorage"));
            }
            catch (Exception ex)
            {
                ShowNotification(InfoBarSeverity.Warning, Loc.GetString("Nav_LearningStorage"), ex.Message);
                _toastService?.ShowWarning(ex.Message, Loc.GetString("Nav_LearningStorage"));
            }
            finally
            {
                if (btn != null) btn.IsEnabled = true;
            }
        }
    }

    private void BtnViewList_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SwitchToListView();
        UpdateViewModeButtons();
        UpdateSelectionModeUI();
    }

    private void BtnViewUnits_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SwitchToUnitView();
        UpdateViewModeButtons();
        UpdateSelectionModeUI();
    }
    private async void ViewUnitWords_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && (fe.Tag as ContextUnitDto ?? fe.DataContext as ContextUnitDto) is ContextUnitDto unit)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
            {
                await ViewModel.FilterByUnitAsync(unit);

                // Sync TopicFilterCombo selection
                if (unit.Id == Guid.Empty)
                {
                    TopicFilterCombo.SelectedIndex = 0;
                }
                else
                {
                    for (int i = 0; i < TopicFilterCombo.Items.Count; i++)
                    {
                        if (TopicFilterCombo.Items[i] is ComboBoxItem cbi && cbi.Tag is Guid gid && gid == unit.Id)
                        {
                            TopicFilterCombo.SelectedIndex = i;
                            break;
                        }
                    }
                }

                UpdateViewModeButtons();
            }, nameof(ViewUnitWords_Click));
        }
    }

    private async void TestUnit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && (fe.Tag as ContextUnitDto ?? fe.DataContext as ContextUnitDto) is ContextUnitDto unit)
        {
            if (unit.Words.Count > 0)
            {
                var navService = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.INavigationService>();
                navService.Navigate(typeof(TestPage), unit.Words.Select(w => w.Id).ToList());
            }
            else
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ShowErrorDialogAsync(Loc.GetString("Vocab_NoWordsInUnitTitle"), string.Format(Loc.GetString("Vocab_NoWordsInUnitTestMsg"), unit.Name)), nameof(TestUnit_Click));
            }
        }
    }

    private async void ReviewUnit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && (fe.Tag as ContextUnitDto ?? fe.DataContext as ContextUnitDto) is ContextUnitDto unit)
        {
            if (unit.Words.Count > 0)
            {
                var navService = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.INavigationService>();
                navService.Navigate(typeof(ReviewPage), unit);
            }
            else
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ShowErrorDialogAsync(Loc.GetString("Vocab_NoWordsInUnitTitle"), string.Format(Loc.GetString("Vocab_NoWordsInUnitReviewMsg"), unit.Name)), nameof(ReviewUnit_Click));
            }
        }
    }
    private async void ClosestSuggestion_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Content is string suggestion)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.ApplyClosestSuggestionAsync(suggestion), nameof(ClosestSuggestion_Click));
        }
    }

    private async void SuggestionsListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is WordSuggestionItemDto suggestion)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.SelectSuggestedWordAsync(suggestion), nameof(SuggestionsListView_ItemClick));
        }
    }
}
