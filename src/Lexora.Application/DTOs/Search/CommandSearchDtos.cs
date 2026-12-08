namespace Lexora.Application.DTOs.Search;

public enum CommandSearchCategory
{
    Vocabulary,
    Grammar,
    Phrase,
    Navigation,
    Action
}

public sealed record CommandSearchItemDto(
    string Id,
    CommandSearchCategory Category,
    string Title,
    string? Subtitle,
    string? LocalizationKey,
    string RouteOrActionId,
    double MatchScore);
