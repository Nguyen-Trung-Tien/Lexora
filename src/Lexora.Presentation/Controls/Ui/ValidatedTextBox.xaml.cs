using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Lexora.Presentation.Controls.Ui;

public sealed partial class ValidatedTextBox : UserControl
{
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(ValidatedTextBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(ValidatedTextBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(ValidatedTextBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ErrorMessageProperty =
        DependencyProperty.Register(nameof(ErrorMessage), typeof(string), typeof(ValidatedTextBox), new PropertyMetadata(string.Empty, OnErrorMessageChanged));

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string ErrorMessage
    {
        get => (string)GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    public ValidatedTextBox()
    {
        InitializeComponent();
        UpdateValidationVisuals();
    }

    private static void OnErrorMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ValidatedTextBox box) box.UpdateValidationVisuals();
    }

    private void UpdateValidationVisuals()
    {
        if (ErrorPanel == null) return;

        bool hasError = !string.IsNullOrWhiteSpace(ErrorMessage);
        ErrorPanel.Visibility = hasError ? Visibility.Visible : Visibility.Collapsed;
        ErrorTextBlock.Text = ErrorMessage ?? string.Empty;

        if (hasError && Microsoft.UI.Xaml.Application.Current.Resources.TryGetValue("LexoraCriticalBrush", out var brushObj) && brushObj is Brush criticalBrush)
        {
            InputBox.BorderBrush = criticalBrush;
        }
        else
        {
            InputBox.ClearValue(Control.BorderBrushProperty);
        }
    }
}
