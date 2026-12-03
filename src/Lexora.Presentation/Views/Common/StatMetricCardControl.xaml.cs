using System.ComponentModel;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Lexora.Presentation.Views.Common;

public sealed partial class StatMetricCardControl : UserControl, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(StatMetricCardControl), new PropertyMetadata("\uE9D2"));

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(StatMetricCardControl), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(object), typeof(StatMetricCardControl), new PropertyMetadata("0", OnVisualChanged));

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(StatMetricCardControl), new PropertyMetadata(string.Empty, OnVisualChanged));

    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(nameof(BadgeText), typeof(string), typeof(StatMetricCardControl), new PropertyMetadata(string.Empty, OnVisualChanged));

    public static readonly DependencyProperty SemanticToneProperty =
        DependencyProperty.Register(nameof(SemanticTone), typeof(string), typeof(StatMetricCardControl), new PropertyMetadata("Accent", OnToneChanged));

    public static readonly DependencyProperty IsInteractiveProperty =
        DependencyProperty.Register(nameof(IsInteractive), typeof(bool), typeof(StatMetricCardControl), new PropertyMetadata(false, OnInteractiveChanged));

    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string FormattedValue => Value?.ToString() ?? "0";

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public string BadgeText
    {
        get => (string)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public string SemanticTone
    {
        get => (string)GetValue(SemanticToneProperty);
        set => SetValue(SemanticToneProperty, value);
    }

    public bool IsInteractive
    {
        get => (bool)GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    public Visibility SubtitleVisibility => string.IsNullOrWhiteSpace(Subtitle) ? Visibility.Collapsed : Visibility.Visible;
    public Visibility BadgeVisibility => string.IsNullOrWhiteSpace(BadgeText) ? Visibility.Collapsed : Visibility.Visible;

    public event EventHandler? CardClicked;

    public StatMetricCardControl()
    {
        InitializeComponent();
        Loaded += (_, _) => ApplyToneBrushes();
        ActualThemeChanged += (_, _) => ApplyToneBrushes();
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatMetricCardControl card)
        {
            card.PropertyChanged?.Invoke(card, new PropertyChangedEventArgs(string.Empty));
            card.Bindings.Update();
        }
    }

    private static void OnToneChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatMetricCardControl card)
        {
            card.ApplyToneBrushes();
        }
    }

    private static void OnInteractiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatMetricCardControl card && card.CardRoot != null && e.NewValue is bool interactive)
        {
            AnimationHelper.SetEnableHoverScale(card.CardRoot, interactive);
            CursorHelper.SetCursor(card.CardRoot, interactive ? "Hand" : "Arrow");
        }
    }

    private void ApplyToneBrushes()
    {
        if (MetricIcon == null || IconBadgeBorder == null) return;

        var (fgKey, bgKey) = (SemanticTone ?? "Accent").ToLowerInvariant() switch
        {
            "success" => ("SystemFillColorSuccessBrush", "SystemFillColorSuccessBackgroundBrush"),
            "caution" => ("SystemFillColorCautionBrush", "SystemFillColorCautionBackgroundBrush"),
            "critical" => ("SystemFillColorCriticalBrush", "SystemFillColorCriticalBackgroundBrush"),
            "neutral" => ("TextFillColorSecondaryBrush", "SubtleFillColorSecondaryBrush"),
            _ => ("AccentTextFillColorPrimaryBrush", "SubtleFillColorSecondaryBrush")
        };

        var fgBrush = ThemeResourceHelper.GetThemeBrush(this, fgKey);
        var bgBrush = ThemeResourceHelper.GetThemeBrush(this, bgKey);

        if (fgBrush != null) MetricIcon.Foreground = fgBrush;
        if (bgBrush != null) IconBadgeBorder.Background = bgBrush;
    }

    private void CardRoot_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (IsInteractive)
        {
            CardClicked?.Invoke(this, EventArgs.Empty);
        }
    }
}
