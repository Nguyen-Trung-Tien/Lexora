using Lexora.Domain.Entities.Learning;

namespace Lexora.Domain.Interfaces;

public interface ILearningSignalRepository : IRepository<LearningSignal>
{
    Task<IReadOnlyList<LearningSignal>> GetRecentSignalsForTargetAsync(
        string targetEntityType,
        Guid targetEntityId,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default);

    Task<int> CountUnresolvedSignalsAsync(
        string targetEntityType,
        Guid targetEntityId,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LearningSignal>> GetUnresolvedSignalsAsync(
        int limit = 50,
        CancellationToken cancellationToken = default);
}
