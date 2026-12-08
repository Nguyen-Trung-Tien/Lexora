using Lexora.Application.DTOs.Search;
using Lexora.Domain.Common;

namespace Lexora.Application.Interfaces.Search;

/// <summary>
/// Global Command Palette search across Vocabulary, Grammar, Phrases, Navigation Hubs, and System Actions.
/// Supports result limits and CancellationToken-based cancellation of superseded queries.
/// </summary>
public interface ICommandSearchService
{
    Task<Result<IReadOnlyList<CommandSearchItemDto>, AppError>> SearchAsync(
        string query,
        int maxResults = 20,
        CancellationToken cancellationToken = default);
}
