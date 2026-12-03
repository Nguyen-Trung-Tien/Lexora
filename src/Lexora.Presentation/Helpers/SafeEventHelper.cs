using System.Diagnostics;
using Lexora.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Lexora.Presentation.Helpers;

/// <summary>
/// Provides safe execution wrappers for UI event handlers and async void callbacks,
/// routing unexpected exceptions to <see cref="IErrorHandlingService"/> instead of crashing the WinUI process.
/// </summary>
public static class SafeEventHelper
{
    public static async void FireAndForget(Func<Task> action, string context)
    {
        await ExecuteSafeAsync(action, context);
    }

    public static async Task ExecuteSafeAsync(Func<Task> action, string context, bool showDialog = false)
    {
        ArgumentNullException.ThrowIfNull(action);

        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            Debug.WriteLine($"[{context}] Operation canceled.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[{context}] Unhandled async event error: {ex}");
            try
            {
                var errorService = App.Current?.Services?.GetService<IErrorHandlingService>();
                if (errorService != null)
                {
                    await errorService.HandleExceptionAsync(ex, context, showDialog: showDialog);
                }
            }
            catch (Exception reportEx)
            {
                Debug.WriteLine($"[{context}] ErrorHandlingService failed: {reportEx}");
            }
        }
    }
}
