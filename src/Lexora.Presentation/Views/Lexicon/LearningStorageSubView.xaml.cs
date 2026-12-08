using Lexora.Application.DTOs;
using Lexora.Presentation.Controls.Shared;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class LearningStorageSubView : UserControl
{
    public LearningStorageViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IConfirmDialogService _confirmDialogService;
    private readonly IToastNotificationService _toastService;
    private DispatcherTimer? _searchDebounceTimer;

    public LearningStorageSubView(LearningStorageViewModel viewModel)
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
            await ViewModel.InitializeAsync();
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
    }

    public void OnLanguageChanged()
    {
        ViewModel.UpdateLanguageState();
        Bindings.Update();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LearningStorageViewModel.IsLoading) or nameof(LearningStorageViewModel.StorageItems))
        {
            SyncCollectionState();
        }
    }

    private void SyncCollectionState()
    {
        if (ViewModel.IsLoading)
            StorageCollectionView.State = CollectionViewState.Loading;
        else if (ViewModel.StorageItems.Count > 0)
            StorageCollectionView.State = CollectionViewState.Populated;
        else if (!string.IsNullOrWhiteSpace(ViewModel.SearchQuery) || ViewModel.SelectedStatusFilter != "All")
            StorageCollectionView.State = CollectionViewState.FilteredEmpty;
        else
            StorageCollectionView.State = CollectionViewState.Empty;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer?.Stop();
        _searchDebounceTimer?.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, object e)
    {
        _searchDebounceTimer?.Stop();
        await ViewModel.SearchAsync(SearchBox.Text ?? string.Empty);
        SyncCollectionState();
    }

    private async void StatusFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string filter })
        {
            await ViewModel.ApplyFilterAsync(filter);
            SyncCollectionState();
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.RefreshAllAsync();
        SyncCollectionState();
    }

    private async void StorageCollectionView_RetryRequested(object sender, RoutedEventArgs e)
    {
        await ViewModel.RefreshAllAsync();
        SyncCollectionState();
    }

    private async void StorageCollectionView_ResetFiltersRequested(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        await ViewModel.ApplyFilterAsync("All");
        await ViewModel.SearchAsync(string.Empty);
        SyncCollectionState();
    }

    private async void PlaySelectedAudio_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItem != null)
        {
            await ViewModel.PlayAudioAsync(ViewModel.SelectedItem.Title);
        }
    }

    private async void MarkSelectedMastered_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItem != null)
        {
            await ViewModel.MarkAsMasteredAsync(ViewModel.SelectedItem);
            SyncCollectionState();
        }
    }

    private async void RemoveSelected_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItem != null) await RemoveWithConfirmAsync(ViewModel.SelectedItem);
    }

    private void StorageItem_RightTapped(object sender, Microsoft.UI.Xaml.Input.RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: LearningStorageItemDto item } anchor) return;

        var flyout = new MenuFlyout();
        var playItem = new MenuFlyoutItem { Text = Loc.GetString("Vocab_PlayUsPronunciation"), Tag = item, Icon = new FontIcon { Glyph = "\uE767" } };
        playItem.Click += ContextPlayAudio_Click;
        var masteredItem = new MenuFlyoutItem { Text = Loc.GetString("Filter_Mastered"), Tag = item, Icon = new FontIcon { Glyph = "\uE73E" } };
        masteredItem.Click += ContextMarkMastered_Click;
        var removeItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Tag = item, Icon = new FontIcon { Glyph = "\uE74D" } };
        removeItem.Click += ContextRemove_Click;

        flyout.Items.Add(playItem);
        flyout.Items.Add(masteredItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(removeItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
    }

    private async void ContextPlayAudio_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: LearningStorageItemDto item })
            await ViewModel.PlayAudioAsync(item.Title);
    }

    private async void ContextMarkMastered_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: LearningStorageItemDto item })
        {
            await ViewModel.MarkAsMasteredAsync(item);
            SyncCollectionState();
        }
    }

    private async void ContextRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: LearningStorageItemDto item })
            await RemoveWithConfirmAsync(item);
    }

    private async Task RemoveWithConfirmAsync(LearningStorageItemDto item)
    {
        var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
        bool confirmed = await _confirmDialogService.ShowConfirmAsync(
            xamlRoot,
            Loc.GetString("Action_Delete"),
            string.Format(Loc.GetString("Storage_DeleteConfirmMessage"), item.Title),
            Loc.GetString("Action_Delete"),
            Loc.GetString("Action_Cancel"),
            isDanger: true);

        if (!confirmed) return;

        await ViewModel.RemoveItemAsync(item);
        SyncCollectionState();
        _toastService.ShowSuccess(Loc.GetString("Msg_DeletedSuccessfully"));
    }
}
