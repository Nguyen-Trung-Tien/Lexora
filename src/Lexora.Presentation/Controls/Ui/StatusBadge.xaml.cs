using Lexora.Presentation.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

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

        bool isLight = ThemeResourceHelper.DetermineIsLight(this);
        (Color bg, Color fg, Color border) = (Tone, isLight) switch
        {
            (StatusBadgeTone.Accent, true) => (Color.FromArgb(255, 235, 243, 252), Color.FromArgb(255, 0, 82, 163), Color.FromArgb(40, 0, 102, 204)),
            (StatusBadgeTone.Accent, false) => (Color.FromArgb(255, 12, 37, 72), Color.FromArgb(255, 96, 205, 255), Color.FromArgb(55, 96, 205, 255)),
            (StatusBadgeTone.Success, true) => (Color.FromArgb(255, 223, 246, 221), Color.FromArgb(255, 8, 116, 67), Color.FromArgb(40, 8, 116, 67)),
            (StatusBadgeTone.Success, false) => (Color.FromArgb(255, 18, 53, 36), Color.FromArgb(255, 108, 203, 95), Color.FromArgb(55, 108, 203, 95)),
            (StatusBadgeTone.Caution, true) => (Color.FromArgb(255, 255, 244, 206), Color.FromArgb(255, 181, 71, 8), Color.FromArgb(45, 181, 71, 8)),
            (StatusBadgeTone.Caution, false) => (Color.FromArgb(255, 67, 53, 25), Color.FromArgb(255, 255, 213, 128), Color.FromArgb(55, 255, 213, 128)),
            (StatusBadgeTone.Critical, true) => (Color.FromArgb(255, 253, 231, 233), Color.FromArgb(255, 217, 45, 32), Color.FromArgb(45, 217, 45, 32)),
            (StatusBadgeTone.Critical, false) => (Color.FromArgb(255, 68, 39, 38), Color.FromArgb(255, 255, 153, 164), Color.FromArgb(55, 255, 153, 164)),
            (_, true) => (Color.FromArgb(255, 238, 242, 246), Color.FromArgb(255, 71, 84, 103), Color.FromArgb(33, 0, 0, 0)),
            (_, false) => (Color.FromArgb(255, 46, 52, 64), Color.FromArgb(255, 197, 197, 197), Color.FromArgb(30, 255, 255, 255))
        };

        BadgeBorder.Background = new SolidColorBrush(bg);
        BadgeBorder.BorderBrush = new SolidColorBrush(border);
        var fgBrush = new SolidColorBrush(fg);
        BadgeText.Foreground = fgBrush;
        BadgeIcon.Foreground = fgBrush;
    }
}
