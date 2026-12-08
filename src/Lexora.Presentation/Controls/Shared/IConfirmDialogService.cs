using Microsoft.UI.Xaml;

namespace Lexora.Presentation.Controls.Shared;

public interface IConfirmDialogService
{
    Task<bool> ShowConfirmAsync(
        XamlRoot xamlRoot,
        string title,
        string message,
        string? confirmText = null,
        string? cancelText = null,
        bool isDanger = false);
}
