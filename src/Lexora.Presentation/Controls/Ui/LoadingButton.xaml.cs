using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Controls.Ui;

public sealed partial class LoadingButton : UserControl
{
    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(nameof(IsLoading), typeof(bool), typeof(LoadingButton), new PropertyMetadata(false, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty ContentTextProperty =
        DependencyProperty.Register(nameof(ContentText), typeof(string), typeof(LoadingButton), new PropertyMetadata(string.Empty, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(LoadingButton), new PropertyMetadata(string.Empty, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty IsDangerProperty =
        DependencyProperty.Register(nameof(IsDanger), typeof(bool), typeof(LoadingButton), new PropertyMetadata(false, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(LoadingButton), new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(LoadingButton), new PropertyMetadata(null));

    public event RoutedEventHandler? Click;

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    public string ContentText
    {
        get => (string)GetValue(ContentTextProperty);
        set => SetValue(ContentTextProperty, value);
    }

    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public bool IsDanger
    {
        get => (bool)GetValue(IsDangerProperty);
        set => SetValue(IsDangerProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public LoadingButton()
    {
        InitializeComponent();
        UpdateVisuals();
        Loaded += (_, _) =>
        {
            if (RootButton != null)
            {
                Motion.CompositionMotion.AttachInteractiveSpring(RootButton, 1.01f, Motion.MotionTokens.PressScale);
            }
        };
    }

    private static void OnVisualStatePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LoadingButton btn)
        {
            btn.UpdateVisuals();
        }
    }

    private void UpdateVisuals()
    {
        if (RootButton == null) return;

        RootButton.IsEnabled = !IsLoading && IsEnabled;
        LoadingRing.IsActive = IsLoading;
        LoadingRing.Visibility = IsLoading ? Visibility.Visible : Visibility.Collapsed;

        bool hasGlyph = !IsLoading && !string.IsNullOrEmpty(IconGlyph);
        GlyphIcon.Glyph = IconGlyph ?? string.Empty;
        GlyphIcon.Visibility = hasGlyph ? Visibility.Visible : Visibility.Collapsed;

        LabelText.Text = ContentText ?? string.Empty;

        var styleKey = IsDanger ? "LexoraDangerButtonStyle" : "LexoraPrimaryButtonStyle";
        if (Microsoft.UI.Xaml.Application.Current.Resources.TryGetValue(styleKey, out var styleObj) && styleObj is Style style)
        {
            RootButton.Style = style;
        }
    }

    private void RootButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsLoading) return;

        Click?.Invoke(this, e);
        if (Command != null && Command.CanExecute(CommandParameter))
        {
            Command.Execute(CommandParameter);
        }
    }
}
