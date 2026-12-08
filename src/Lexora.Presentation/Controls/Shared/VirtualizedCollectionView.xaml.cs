using Lexora.Domain.Common;
using Lexora.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Controls.Shared;

public sealed partial class VirtualizedCollectionView : UserControl
{
    public static readonly DependencyProperty StateProperty =
        DependencyProperty.Register(nameof(State), typeof(CollectionViewState), typeof(VirtualizedCollectionView), new PropertyMetadata(CollectionViewState.Populated, OnStateChanged));

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(VirtualizedCollectionView), new PropertyMetadata(null));

    public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(VirtualizedCollectionView), new PropertyMetadata(null));

    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(nameof(SelectionMode), typeof(ListViewSelectionMode), typeof(VirtualizedCollectionView), new PropertyMetadata(ListViewSelectionMode.Single));

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(VirtualizedCollectionView), new PropertyMetadata(null));

    public static readonly DependencyProperty IsItemClickEnabledProperty =
        DependencyProperty.Register(nameof(IsItemClickEnabled), typeof(bool), typeof(VirtualizedCollectionView), new PropertyMetadata(false));

    public static readonly DependencyProperty ErrorProperty =
        DependencyProperty.Register(nameof(Error), typeof(AppError), typeof(VirtualizedCollectionView), new PropertyMetadata(null, OnStateChanged));

    public static readonly DependencyProperty EmptyIconGlyphProperty =
        DependencyProperty.Register(nameof(EmptyIconGlyph), typeof(string), typeof(VirtualizedCollectionView), new PropertyMetadata("\uE8F1", OnStateChanged));

    public static readonly DependencyProperty EmptyTitleProperty =
        DependencyProperty.Register(nameof(EmptyTitle), typeof(string), typeof(VirtualizedCollectionView), new PropertyMetadata(string.Empty, OnStateChanged));

    public static readonly DependencyProperty EmptyDescriptionProperty =
        DependencyProperty.Register(nameof(EmptyDescription), typeof(string), typeof(VirtualizedCollectionView), new PropertyMetadata(string.Empty, OnStateChanged));

    public static readonly DependencyProperty EmptyActionTextProperty =
        DependencyProperty.Register(nameof(EmptyActionText), typeof(string), typeof(VirtualizedCollectionView), new PropertyMetadata(string.Empty, OnStateChanged));

    public event ItemClickEventHandler? ItemClick;
    public event SelectionChangedEventHandler? SelectionChanged;
    public event RoutedEventHandler? RetryRequested;
    public event RoutedEventHandler? ResetFiltersRequested;
    public event RoutedEventHandler? EmptyActionRequested;

    public CollectionViewState State
    {
        get => (CollectionViewState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public object? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public ListViewSelectionMode SelectionMode
    {
        get => (ListViewSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public bool IsItemClickEnabled
    {
        get => (bool)GetValue(IsItemClickEnabledProperty);
        set => SetValue(IsItemClickEnabledProperty, value);
    }

    public AppError? Error
    {
        get => (AppError?)GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }

    public string EmptyIconGlyph
    {
        get => (string)GetValue(EmptyIconGlyphProperty);
        set => SetValue(EmptyIconGlyphProperty, value);
    }

    public string EmptyTitle
    {
        get => (string)GetValue(EmptyTitleProperty);
        set => SetValue(EmptyTitleProperty, value);
    }

    public string EmptyDescription
    {
        get => (string)GetValue(EmptyDescriptionProperty);
        set => SetValue(EmptyDescriptionProperty, value);
    }

    public string EmptyActionText
    {
        get => (string)GetValue(EmptyActionTextProperty);
        set => SetValue(EmptyActionTextProperty, value);
    }

    public VirtualizedCollectionView()
    {
        InitializeComponent();
        UpdateStateVisuals();
    }

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is VirtualizedCollectionView view) view.UpdateStateVisuals();
    }

    private void UpdateStateVisuals()
    {
        if (LoadingPanel == null) return;

        var loc = App.Current?.Services?.GetService<ILocalizationService>();

        LoadingPanel.Visibility = State == CollectionViewState.Loading ? Visibility.Visible : Visibility.Collapsed;
        EmptyView.Visibility = (State == CollectionViewState.Empty || State == CollectionViewState.FilteredEmpty)
            ? Visibility.Visible
            : Visibility.Collapsed;
        ErrorView.Visibility = State == CollectionViewState.Error ? Visibility.Visible : Visibility.Collapsed;
        InnerListView.Visibility = State == CollectionViewState.Populated ? Visibility.Visible : Visibility.Collapsed;

        if (State == CollectionViewState.FilteredEmpty)
        {
            EmptyView.IconGlyph = "\uE71C";
            EmptyView.Title = loc?.GetString("Shared_FilteredEmptyTitle") ?? "No matching results";
            EmptyView.Description = loc?.GetString("Shared_FilteredEmptyDesc") ?? string.Empty;
            EmptyView.ActionText = loc?.GetString("Shared_ResetFilters") ?? "Reset Filters";
        }
        else if (State == CollectionViewState.Empty)
        {
            EmptyView.IconGlyph = EmptyIconGlyph;
            EmptyView.Title = EmptyTitle;
            EmptyView.Description = EmptyDescription;
            EmptyView.ActionText = EmptyActionText;
        }
        else if (State == CollectionViewState.Error)
        {
            ErrorView.Error = Error;
        }
    }

    private void EmptyView_ActionRequested(object sender, RoutedEventArgs e)
    {
        if (State == CollectionViewState.FilteredEmpty)
        {
            ResetFiltersRequested?.Invoke(this, e);
        }
        else
        {
            EmptyActionRequested?.Invoke(this, e);
        }
    }

    private void ErrorView_RetryRequested(object sender, RoutedEventArgs e)
    {
        RetryRequested?.Invoke(this, e);
    }

    private void InnerListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        ItemClick?.Invoke(this, e);
    }

    private void InnerListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectionChanged?.Invoke(this, e);
    }

    public IList<object> SelectedItems => InnerListView.SelectedItems;

    public void SelectAll() => InnerListView.SelectAll();

    public void ClearSelection() => InnerListView.SelectedItems.Clear();
}
