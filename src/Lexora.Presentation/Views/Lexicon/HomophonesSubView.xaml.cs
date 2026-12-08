using Lexora.Application.DTOs;
using Lexora.Presentation.Controls.Shared;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class HomophonesSubView : UserControl
{
    public HomophonesViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IConfirmDialogService _confirmDialogService;
    private readonly IToastNotificationService _toastService;
    private DispatcherTimer? _searchDebounceTimer;
    private CancellationTokenSource? _viewCts;

    public HomophonesSubView(HomophonesViewModel viewModel)
    {
        ViewModel = viewModel;
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();
        _confirmDialogService = App.Current.Services.GetRequiredService<IConfirmDialogService>();
        _toastService = App.Current.Services.GetRequiredService<IToastNotificationService>();

        InitializeComponent();

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += async (_, _) =>
        {
            _viewCts?.Cancel();
            _viewCts?.Dispose();
            _viewCts = new CancellationTokenSource();
            await ViewModel.LoadGroupsAsync(_viewCts.Token);
            SyncCollectionState();
        };
    }

    public void Cleanup()
    {
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        if (_searchDebounceTimer != null)
        {
            _searchDebounceTimer.Stop();
            _searchDebounceTimer.Tick -= SearchDebounceTimer_Tick;
            _searchDebounceTimer = null;
        }
        _viewCts?.Cancel();
        _viewCts?.Dispose();
        _viewCts = null;
    }

    public void OnLanguageChanged() => Bindings.Update();

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(HomophonesViewModel.IsLoading) or nameof(HomophonesViewModel.Groups))
        {
            SyncCollectionState();
        }
    }

    private void SyncCollectionState()
    {
        if (ViewModel.IsLoading)
            HomophonesCollectionView.State = CollectionViewState.Loading;
        else if (ViewModel.Groups.Count > 0)
            HomophonesCollectionView.State = CollectionViewState.Populated;
        else if (!string.IsNullOrWhiteSpace(ViewModel.SearchQuery))
            HomophonesCollectionView.State = CollectionViewState.FilteredEmpty;
        else
            HomophonesCollectionView.State = CollectionViewState.Empty;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer?.Stop();
        _searchDebounceTimer?.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, object e)
    {
        _searchDebounceTimer?.Stop();
        ViewModel.SearchQuery = SearchBox.Text ?? string.Empty;
        await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void HomophonesCollectionView_RetryRequested(object sender, RoutedEventArgs e)
    {
        await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void HomophonesCollectionView_ResetFiltersRequested(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        ViewModel.SearchQuery = string.Empty;
        await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private void PrevPage_Click(object sender, RoutedEventArgs e) => ViewModel.PreviousPage();
    private void NextPage_Click(object sender, RoutedEventArgs e) => ViewModel.NextPage();

    private async void PlayItemAudio_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string term })
        {
            await ViewModel.PlayAudioAsync(term, _viewCts?.Token ?? CancellationToken.None);
        }
    }

    private void HomophoneGroup_RightTapped(object sender, Microsoft.UI.Xaml.Input.RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: HomophoneGroupDto group } anchor) return;

        var flyout = new MenuFlyout();
        var deleteItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Tag = group, Icon = new FontIcon { Glyph = "\uE74D" } };
        deleteItem.Click += ContextDelete_Click;
        flyout.Items.Add(deleteItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
    }

    private async void ContextDelete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: HomophoneGroupDto group }) return;

        var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
        bool confirmed = await _confirmDialogService.ShowConfirmAsync(
            xamlRoot,
            Loc.GetString("Action_Delete"),
            string.Format(Loc.GetString("Homophones_DeleteConfirmMessage"), group.TermsSummary),
            Loc.GetString("Action_Delete"),
            Loc.GetString("Action_Cancel"),
            isDanger: true);

        if (!confirmed) return;

        await ViewModel.DeleteGroupAsync(group.Id, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
        _toastService.ShowSuccess(Loc.GetString("Msg_DeletedSuccessfully"));
    }
}
