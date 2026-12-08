using Lexora.Domain.Entities.Learning;
using Lexora.Domain.Interfaces;
using Lexora.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Repositories;

public class LearningSignalRepository : Repository<LearningSignal>, ILearningSignalRepository
{
    public LearningSignalRepository(LexoraDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<LearningSignal>> GetRecentSignalsForTargetAsync(
        string targetEntityType,
        Guid targetEntityId,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(s => s.TargetEntityType == targetEntityType
                        && s.TargetEntityId == targetEntityId
                        && s.CreatedAtUtc >= sinceUtc)
            .OrderByDescending(s => s.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<int> CountUnresolvedSignalsAsync(
        string targetEntityType,
        Guid targetEntityId,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .CountAsync(s => !s.IsResolved
                             && s.TargetEntityType == targetEntityType
                             && s.TargetEntityId == targetEntityId
                             && s.CreatedAtUtc >= sinceUtc,
                        cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<LearningSignal>> GetUnresolvedSignalsAsync(
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(s => !s.IsResolved)
            .OrderByDescending(s => s.Severity)
            .ThenByDescending(s => s.CreatedAtUtc)
            .Take(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
