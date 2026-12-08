namespace Lexora.Presentation.Services;

/// <summary>
/// Strongly-typed boot progress payload reported from startup initialization to SplashWindow.
/// </summary>
public readonly record struct BootProgress(
    double Progress,
    string StatusMessage,
    string? StepKey = null);
