using Lexora.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Helpers;

/// <summary>
/// Centralized helper for preparing and displaying WinUI 3 ContentDialogs with
/// guaranteed XamlRoot binding and Light/Dark/System RequestedTheme synchronization.
/// </summary>
public static class DialogHelper
{
    /// <summary>
    /// Resolves the concrete ElementTheme (Light or Dark) currently active in the application.
    /// Never returns ElementTheme.Default for popup/dialog surfaces so WinUI 3 popups always
    /// match the live MainWindow theme instead of falling back to startup Application.RequestedTheme.
    /// </summary>
    public static ElementTheme ResolveActualTheme(XamlRoot? preferredRoot = null)
    {
        try
        {
            var themeService = App.Current?.Services?.GetService<IThemeService>();
            if (themeService != null && themeService.CurrentTheme != ElementTheme.Default)
            {
                return themeService.CurrentTheme;
            }
        }
        catch
        {
            // Fall through to visual tree / system theme detection
        }

        if (App.Current?.MainWindow?.Content is FrameworkElement mainRoot
            && mainRoot.ActualTheme != ElementTheme.Default)
        {
            return mainRoot.ActualTheme;
        }

        if (preferredRoot?.Content is FrameworkElement preferredFe
            && preferredFe.ActualTheme != ElementTheme.Default)
        {
            return preferredFe.ActualTheme;
        }

        return ThemeResourceHelper.DetermineIsLight() ? ElementTheme.Light : ElementTheme.Dark;
    }

    /// <summary>
    /// Resolves the most stable XamlRoot for hosting a ContentDialog.
    /// </summary>
    public static XamlRoot? ResolveXamlRoot(XamlRoot? preferredRoot = null)
    {
        return App.Current?.MainWindow?.Content?.XamlRoot ?? preferredRoot;
    }

    /// <summary>
    /// Enforces XamlRoot, concrete RequestedTheme, and standard Lexora dialog styling
    /// immediately before a ContentDialog is displayed.
    /// </summary>
    public static void PrepareDialog(ContentDialog dialog, XamlRoot? preferredRoot = null)
    {
        ArgumentNullException.ThrowIfNull(dialog);

        var stableRoot = ResolveXamlRoot(preferredRoot) ?? dialog.XamlRoot;
        if (stableRoot != null)
        {
            dialog.XamlRoot = stableRoot;
        }

        dialog.RequestedTheme = ResolveActualTheme(stableRoot);

        if (dialog.Style == null
            && Microsoft.UI.Xaml.Application.Current?.Resources.TryGetValue("LexoraContentDialogStyle", out var styleObj) == true
            && styleObj is Style dialogStyle)
        {
            dialog.Style = dialogStyle;
        }
    }

    /// <summary>
    /// Prepares and displays a ContentDialog safely via SafeDialogExtensions.
    /// </summary>
    public static Task<ContentDialogResult> ShowDialogAsync(ContentDialog dialog, XamlRoot? preferredRoot = null)
    {
        PrepareDialog(dialog, preferredRoot);
        return dialog.ShowAsyncSafe(preferredRoot);
    }
}
