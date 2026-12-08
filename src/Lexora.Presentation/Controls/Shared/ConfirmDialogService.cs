using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Controls.Shared;

public sealed class ConfirmDialogService(ILocalizationService localizationService) : IConfirmDialogService
{
    private readonly ILocalizationService _localizationService = localizationService
        ?? throw new ArgumentNullException(nameof(localizationService));

    public async Task<bool> ShowConfirmAsync(
        XamlRoot xamlRoot,
        string title,
        string message,
        string? confirmText = null,
        string? cancelText = null,
        bool isDanger = false)
    {
        ArgumentNullException.ThrowIfNull(xamlRoot);

        var dialog = new ContentDialog
        {
            Title = title,
            Content = new ScrollViewer
            {
                MaxHeight = 320,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = new TextBlock
                {
                    Text = message,
                    TextWrapping = TextWrapping.Wrap
                }
            },
            PrimaryButtonText = confirmText ?? _localizationService.GetString("Shared_Confirm"),
            CloseButtonText = cancelText ?? _localizationService.GetString("Shared_Cancel"),
            DefaultButton = isDanger ? ContentDialogButton.Close : ContentDialogButton.Primary
        };

        if (isDanger && Microsoft.UI.Xaml.Application.Current.Resources.TryGetValue("LexoraDangerButtonStyle", out var dangerStyleObj) && dangerStyleObj is Style dangerStyle)
        {
            dialog.PrimaryButtonStyle = dangerStyle;
        }

        var result = await DialogHelper.ShowDialogAsync(dialog, xamlRoot);
        return result == ContentDialogResult.Primary;
    }
}
