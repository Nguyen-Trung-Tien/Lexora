using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;

namespace Lexora.Presentation.Controls.Ui;

[ContentProperty(Name = nameof(CardContent))]
public sealed partial class BentoCard : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(BentoCard), new PropertyMetadata(string.Empty, OnHeaderChanged));

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(BentoCard), new PropertyMetadata(string.Empty, OnHeaderChanged));

    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(BentoCard), new PropertyMetadata(string.Empty, OnHeaderChanged));

    public static readonly DependencyProperty HeaderActionProperty =
        DependencyProperty.Register(nameof(HeaderAction), typeof(object), typeof(BentoCard), new PropertyMetadata(null, OnHeaderChanged));

    public static readonly DependencyProperty CardContentProperty =
        DependencyProperty.Register(nameof(CardContent), typeof(object), typeof(BentoCard), new PropertyMetadata(null, OnContentChanged));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public object? HeaderAction
    {
        get => GetValue(HeaderActionProperty);
        set => SetValue(HeaderActionProperty, value);
    }

    public object? CardContent
    {
        get => GetValue(CardContentProperty);
        set => SetValue(CardContentProperty, value);
    }

    public BentoCard()
    {
        InitializeComponent();
        UpdateHeader();
        Loaded += (_, _) =>
        {
            if (CardBorder != null)
            {
                Motion.CompositionMotion.AttachInteractiveSpring(CardBorder, Motion.MotionTokens.HoverScale, Motion.MotionTokens.PressScale);
            }
        };
    }

    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is BentoCard card) card.UpdateHeader();
    }

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is BentoCard card && card.BodyPresenter != null)
        {
            card.BodyPresenter.Content = e.NewValue;
        }
    }

    private void UpdateHeader()
    {
        if (HeaderGrid == null) return;

        bool hasTitle = !string.IsNullOrWhiteSpace(Title);
        bool hasSubtitle = !string.IsNullOrWhiteSpace(Subtitle);
        bool hasGlyph = !string.IsNullOrWhiteSpace(IconGlyph);
        bool hasAction = HeaderAction != null;

        HeaderGrid.Visibility = (hasTitle || hasSubtitle || hasGlyph || hasAction)
            ? Visibility.Visible
            : Visibility.Collapsed;

        TitleText.Text = Title ?? string.Empty;
        TitleText.Visibility = hasTitle ? Visibility.Visible : Visibility.Collapsed;

        SubtitleText.Text = Subtitle ?? string.Empty;
        SubtitleText.Visibility = hasSubtitle ? Visibility.Visible : Visibility.Collapsed;

        HeaderIcon.Glyph = IconGlyph ?? string.Empty;
        IconBadge.Visibility = hasGlyph ? Visibility.Visible : Visibility.Collapsed;

        HeaderActionPresenter.Content = HeaderAction;
    }
}
