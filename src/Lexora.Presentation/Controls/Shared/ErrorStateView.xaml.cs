using System.Windows.Input;
using Lexora.Domain.Common;
using Lexora.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace Lexora.Presentation.Controls.Shared;

public sealed partial class ErrorStateView : UserControl
{
    public static readonly DependencyProperty ErrorProperty =
        DependencyProperty.Register(nameof(Error), typeof(AppError), typeof(ErrorStateView), new PropertyMetadata(null, OnErrorChanged));

    public static readonly DependencyProperty RetryCommandProperty =
        DependencyProperty.Register(nameof(RetryCommand), typeof(ICommand), typeof(ErrorStateView), new PropertyMetadata(null));

    public static readonly DependencyProperty ShowRetryProperty =
        DependencyProperty.Register(nameof(ShowRetry), typeof(bool), typeof(ErrorStateView), new PropertyMetadata(true, OnErrorChanged));

    public event RoutedEventHandler? RetryRequested;

    public AppError? Error
    {
        get => (AppError?)GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }

    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }

    public bool ShowRetry
    {
        get => (bool)GetValue(ShowRetryProperty);
        set => SetValue(ShowRetryProperty, value);
    }

    public ErrorStateView()
    {
        InitializeComponent();
        UpdateVisuals();
    }

    private static void OnErrorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ErrorStateView view) view.UpdateVisuals();
    }

    public void UpdateVisuals()
    {
        if (TitleTextBlock == null) return;

        var loc = App.Current?.Services?.GetService<ILocalizationService>();
        var errorLocalizer = App.Current?.Services?.GetService<IErrorMessageLocalizer>();

        TitleTextBlock.Text = loc?.GetString("Shared_ErrorDefaultTitle") ?? "Error";
        RetryButtonText.Text = loc?.GetString("Shared_Retry") ?? "Retry";
        CopyButtonText.Text = loc?.GetString("Shared_Copy") ?? "Copy";
        CorrelationLabelText.Text = $"{loc?.GetString("Shared_CorrelationIdLabel") ?? "ID"}:";
        RetryButton.Visibility = ShowRetry ? Visibility.Visible : Visibility.Collapsed;

        if (Error != null)
        {
            MessageTextBlock.Text = errorLocalizer != null
                ? errorLocalizer.GetLocalizedMessage(Error)
                : (loc?.GetString(Error.LocalizationKey) ?? Error.Code);

            bool hasCorrelation = !string.IsNullOrWhiteSpace(Error.CorrelationId);
            CorrelationPanel.Visibility = hasCorrelation ? Visibility.Visible : Visibility.Collapsed;
            CorrelationIdText.Text = Error.CorrelationId ?? string.Empty;
        }
        else
        {
            MessageTextBlock.Text = loc?.GetString(ErrorCodes.InternalUnexpectedError) ?? string.Empty;
            CorrelationPanel.Visibility = Visibility.Collapsed;
        }
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (Error == null || string.IsNullOrWhiteSpace(Error.CorrelationId)) return;

        var pkg = new DataPackage();
        pkg.SetText($"{Error.Code} | {Error.CorrelationId}");
        Clipboard.SetContent(pkg);

        var loc = App.Current?.Services?.GetService<ILocalizationService>();
        CopyButtonText.Text = loc?.GetString("Shared_Copied") ?? "Copied";
    }

    private void RetryButton_Click(object sender, RoutedEventArgs e)
    {
        RetryRequested?.Invoke(this, e);
        if (RetryCommand != null && RetryCommand.CanExecute(null))
        {
            RetryCommand.Execute(null);
        }
    }
}
