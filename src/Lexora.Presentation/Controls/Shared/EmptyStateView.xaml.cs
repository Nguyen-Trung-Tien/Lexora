using System.Windows.Input;
using Lexora.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Controls.Shared;

public sealed partial class EmptyStateView : UserControl
{
    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(EmptyStateView), new PropertyMetadata("\uE8F1", OnVisualChanged));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(EmptyStateView), new PropertyMetadata(string.Empty, OnVisualChanged));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(EmptyStateView), new PropertyMetadata(string.Empty, OnVisualChanged));

    public static readonly DependencyProperty ActionTextProperty =
        DependencyProperty.Register(nameof(ActionText), typeof(string), typeof(EmptyStateView), new PropertyMetadata(string.Empty, OnVisualChanged));

    public static readonly DependencyProperty ActionCommandProperty =
        DependencyProperty.Register(nameof(ActionCommand), typeof(ICommand), typeof(EmptyStateView), new PropertyMetadata(null));

    public event RoutedEventHandler? ActionRequested;

    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public string ActionText
    {
        get => (string)GetValue(ActionTextProperty);
        set => SetValue(ActionTextProperty, value);
    }

    public ICommand? ActionCommand
    {
        get => (ICommand?)GetValue(ActionCommandProperty);
        set => SetValue(ActionCommandProperty, value);
    }

    public EmptyStateView()
    {
        InitializeComponent();
        UpdateVisuals();
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is EmptyStateView view) view.UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        if (TitleTextBlock == null) return;

        var loc = App.Current?.Services?.GetService<ILocalizationService>();

        IconGlyphView.Glyph = string.IsNullOrWhiteSpace(IconGlyph) ? "\uE8F1" : IconGlyph;
        TitleTextBlock.Text = !string.IsNullOrWhiteSpace(Title)
            ? Title
            : loc?.GetString("Shared_EmptyDefaultTitle") ?? string.Empty;

        DescriptionTextBlock.Text = !string.IsNullOrWhiteSpace(Description)
            ? Description
            : loc?.GetString("Shared_EmptyDefaultDesc") ?? string.Empty;

        bool hasAction = !string.IsNullOrWhiteSpace(ActionText);
        ActionButton.Content = ActionText ?? string.Empty;
        ActionButton.Visibility = hasAction ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        ActionRequested?.Invoke(this, e);
        if (ActionCommand != null && ActionCommand.CanExecute(null))
        {
            ActionCommand.Execute(null);
        }
    }
}
