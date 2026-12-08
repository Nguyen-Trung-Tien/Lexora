namespace Lexora.Presentation.Services;

/// <summary>
/// Platform-agnostic dispatcher abstraction so ViewModels can marshal continuations
/// back to the UI thread without directly coupling to WinUI DispatcherQueue.
/// </summary>
public interface IDispatcherService
{
    Task EnsureOnUIThreadAsync();
}
