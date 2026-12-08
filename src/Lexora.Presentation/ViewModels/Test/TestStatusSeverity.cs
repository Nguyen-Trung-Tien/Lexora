namespace Lexora.Presentation.ViewModels;

/// <summary>
/// Presentation-independent status banner severity for TestViewModel,
/// mapped to WinUI InfoBarSeverity in the View layer.
/// </summary>
public enum TestStatusSeverity
{
    Informational = 0,
    Success = 1,
    Warning = 2,
    Error = 3
}
