namespace Lexora.Presentation.Services;

/// <summary>
/// Explicit contract for Pages whose ViewModel owns an isolated DI IServiceScope.
/// Eliminates reflection lookups during navigation scope cleanup.
/// </summary>
public interface IScopedPage
{
    object? ScopedViewModel { get; }
}
