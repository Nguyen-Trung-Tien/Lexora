using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Lexora.Presentation.Controls.Ui;

public enum StatusBadgeTone
{
    Neutral,
    Accent,
    Success,
    Caution,
    Critical
}

public sealed partial class StatusBadge : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(StatusBadge), new PropertyMetadata(string.Empty, OnBadgeChanged));

    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(StatusBadge), new PropertyMetadata(string.Empty, OnBadgeChanged));

    public static readonly DependencyProperty ToneProperty =
        DependencyProperty.Register(nameof(Tone), typeof(StatusBadgeTone), typeof(StatusBadge), new PropertyMetadata(StatusBadgeTone.Neutral, OnBadgeChanged));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public StatusBadgeTone Tone
    {
        get => (StatusBadgeTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public StatusBadge()
    {
        InitializeComponent();
        ActualThemeChanged += (_, _) => UpdateBadgeVisuals();
        UpdateBadgeVisuals();
    }

    private static void OnBadgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatusBadge badge) badge.UpdateBadgeVisuals();
    }

    private void UpdateBadgeVisuals()
    {
        if (BadgeBorder == null) return;

        BadgeText.Text = Text ?? string.Empty;

        bool hasGlyph = !string.IsNullOrWhiteSpace(IconGlyph);
        BadgeIcon.Glyph = IconGlyph ?? string.Empty;
        BadgeIcon.Visibility = hasGlyph ? Visibility.Visible : Visibility.Collapsed;

        var (bgKey, fgKey) = Tone switch
        {
            StatusBadgeTone.Accent => ("LexoraAccentSubtleBgBrush", "LexoraAccentBrush"),
            StatusBadgeTone.Success => ("LexoraSuccessBgBrush", "LexoraSuccessBrush"),
            StatusBadgeTone.Caution => ("LexoraCautionBgBrush", "LexoraCautionBrush"),
            StatusBadgeTone.Critical => ("LexoraCriticalBgBrush", "LexoraCriticalBrush"),
            _ => ("LexoraSurface2Brush", "LexoraTextSecondaryBrush")
        };

        BadgeBorder.Background = ResolveBrush(bgKey);
        BadgeBorder.BorderBrush = ResolveBrush("LexoraHairlineBorderBrush");
        var fg = ResolveBrush(fgKey);
        BadgeText.Foreground = fg;
        BadgeIcon.Foreground = fg;
    }

    private static Brush? ResolveBrush(string key)
    {
        if (Microsoft.UI.Xaml.Application.Current.Resources.TryGetValue(key, out var obj) && obj is Brush brush)
        {
            return brush;
        }
        return null;
    }
}
