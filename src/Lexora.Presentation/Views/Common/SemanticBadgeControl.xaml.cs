using Lexora.Presentation.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Views.Common;

public sealed partial class SemanticBadgeControl : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(SemanticBadgeControl), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(SemanticBadgeControl), new PropertyMetadata(string.Empty, OnVisualChanged));

    public static readonly DependencyProperty ToneProperty =
        DependencyProperty.Register(nameof(Tone), typeof(string), typeof(SemanticBadgeControl), new PropertyMetadata("Neutral", OnToneChanged));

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

    public string Tone
    {
        get => (string)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public Visibility IconVisibility => string.IsNullOrWhiteSpace(IconGlyph) ? Visibility.Collapsed : Visibility.Visible;

    public SemanticBadgeControl()
    {
        InitializeComponent();
        Loaded += (_, _) => ApplyTone();
        ActualThemeChanged += (_, _) => ApplyTone();
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SemanticBadgeControl badge)
        {
            badge.Bindings.Update();
        }
    }

    private static void OnToneChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SemanticBadgeControl badge)
        {
            badge.ApplyTone();
        }
    }

    private void ApplyTone()
    {
        if (BadgeRoot == null || BadgeLabel == null || BadgeIcon == null) return;

        var (fgKey, bgKey, borderKey) = (Tone ?? "Neutral").ToLowerInvariant() switch
        {
            "accent" => ("AccentTextFillColorPrimaryBrush", "LexoraOptionSelectedBackgroundBrush", "LexoraHeroCardBorderBrush"),
            "success" => ("SystemFillColorSuccessBrush", "SystemFillColorSuccessBackgroundBrush", "SystemFillColorSuccessBrush"),
            "caution" => ("SystemFillColorCautionBrush", "SystemFillColorCautionBackgroundBrush", "SystemFillColorCautionBrush"),
            "critical" => ("SystemFillColorCriticalBrush", "SystemFillColorCriticalBackgroundBrush", "SystemFillColorCriticalBrush"),
            _ => ("TextFillColorSecondaryBrush", "SubtleFillColorSecondaryBrush", "CardStrokeColorDefaultBrush")
        };

        var fg = ThemeResourceHelper.GetThemeBrush(this, fgKey);
        var bg = ThemeResourceHelper.GetThemeBrush(this, bgKey);
        var border = ThemeResourceHelper.GetThemeBrush(this, borderKey);

        if (fg != null)
        {
            BadgeLabel.Foreground = fg;
            BadgeIcon.Foreground = fg;
        }
        if (bg != null) BadgeRoot.Background = bg;
        if (border != null) BadgeRoot.BorderBrush = border;
    }
}
