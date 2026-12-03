using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Views.Common;

public sealed partial class SearchFilterToolbarControl : UserControl
{
    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(nameof(SearchText), typeof(string), typeof(SearchFilterToolbarControl),
            new PropertyMetadata(string.Empty, OnSearchTextChanged));

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(SearchFilterToolbarControl),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DebounceMillisecondsProperty =
        DependencyProperty.Register(nameof(DebounceMilliseconds), typeof(int), typeof(SearchFilterToolbarControl),
            new PropertyMetadata(240, OnDebounceChanged));

    public static readonly DependencyProperty FilterContentProperty =
        DependencyProperty.Register(nameof(FilterContent), typeof(object), typeof(SearchFilterToolbarControl),
            new PropertyMetadata(null));

    public static readonly DependencyProperty TrailingActionsContentProperty =
        DependencyProperty.Register(nameof(TrailingActionsContent), typeof(object), typeof(SearchFilterToolbarControl),
            new PropertyMetadata(null));

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public int DebounceMilliseconds
    {
        get => (int)GetValue(DebounceMillisecondsProperty);
        set => SetValue(DebounceMillisecondsProperty, value);
    }

    public object? FilterContent
    {
        get => GetValue(FilterContentProperty);
        set => SetValue(FilterContentProperty, value);
    }

    public object? TrailingActionsContent
    {
        get => GetValue(TrailingActionsContentProperty);
        set => SetValue(TrailingActionsContentProperty, value);
    }

    public event EventHandler<string>? SearchQueryChanged;
    public event EventHandler<string>? SearchSubmitted;

    private readonly DispatcherTimer _debounceTimer;
    private bool _suppressNextDebounce;

    public SearchFilterToolbarControl()
    {
        InitializeComponent();

        _debounceTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(Math.Max(50, DebounceMilliseconds))
        };
        _debounceTimer.Tick += OnDebounceTick;

        Loaded += (_, _) =>
        {
            _debounceTimer.Tick -= OnDebounceTick;
            _debounceTimer.Tick += OnDebounceTick;
        };

        Unloaded += (_, _) =>
        {
            _debounceTimer.Stop();
            _debounceTimer.Tick -= OnDebounceTick;
        };
    }

    private static void OnDebounceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchFilterToolbarControl ctrl && e.NewValue is int ms)
        {
            ctrl._debounceTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(50, ms));
        }
    }

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchFilterToolbarControl ctrl && ctrl.SearchInput != null)
        {
            var next = e.NewValue as string ?? string.Empty;
            if (!string.Equals(ctrl.SearchInput.Text, next, StringComparison.Ordinal))
            {
                ctrl._suppressNextDebounce = true;
                ctrl.SearchInput.Text = next;
            }
        }
    }

    private void OnDebounceTick(object? sender, object e)
    {
        _debounceTimer.Stop();
        SearchQueryChanged?.Invoke(this, SearchText ?? string.Empty);
    }

    private void SearchInput_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (_suppressNextDebounce)
        {
            _suppressNextDebounce = false;
            return;
        }

        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput || args.Reason == AutoSuggestionBoxTextChangeReason.ProgrammaticChange)
        {
            var currentText = sender.Text ?? string.Empty;
            if (!string.Equals(SearchText, currentText, StringComparison.Ordinal))
            {
                SearchText = currentText;
            }

            _debounceTimer.Stop();
            _debounceTimer.Start();
        }
    }

    private void SearchInput_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        _debounceTimer.Stop();
        var query = args.QueryText ?? sender.Text ?? string.Empty;
        SearchSubmitted?.Invoke(this, query);
    }

    public void FocusSearchInput()
    {
        SearchInput?.Focus(FocusState.Programmatic);
    }
}
