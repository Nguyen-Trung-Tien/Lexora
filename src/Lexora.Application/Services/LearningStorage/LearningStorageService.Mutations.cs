using Lexora.Application.Common;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Application.SpacedRepetition;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;
using Lexora.Domain.Interfaces;

namespace Lexora.Application.Services;

public partial class LearningStorageService
{
    public async Task<int> MoveGrammarsToStorageAsync(
        IEnumerable<Guid> grammarRuleIds,
        StorageAdditionReason reason = StorageAdditionReason.Manual,
        string? note = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grammarRuleIds);
        var idList = grammarRuleIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (idList.Count == 0) return 0;

        int added = 0;
        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var id in idList)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var existing = await _storageRepo.GetByGrammarRuleIdAsync(id, cancellationToken);
                if (existing != null)
                {
                    if (reason != StorageAdditionReason.Manual)
                    {
                        existing.ReasonAdded = reason;
                    }
                    if (!string.IsNullOrWhiteSpace(note))
                    {
                        existing.Note = note.Trim();
                    }
                    if (existing.Status == StorageLearningStatus.Mastered && reason != StorageAdditionReason.Manual)
                    {
                        existing.Status = StorageLearningStatus.Weak;
                        existing.NextReviewAt = DateTime.UtcNow;
                        existing.IntervalDays = 1;
                    }
                    existing.UpdatedAt = DateTime.UtcNow;
                    await _storageRepo.UpdateAsync(existing, cancellationToken);
                }
                else
                {
                    var rule = await _grammarRepo.GetWithExamplesAsync(id, cancellationToken);
                    if (rule == null) continue;

                    var newItem = new LearningStorageItem
                    {
                        ItemType = StorageItemType.Grammar,
                        GrammarRuleId = rule.Id,
                        Status = reason == StorageAdditionReason.MultipleErrors ? StorageLearningStatus.Weak : StorageLearningStatus.Learning,
                        ReasonAdded = reason,
                        Note = note?.Trim(),
                        EaseFactor = 2.5,
                        IntervalDays = 1,
                        Repetitions = 0,
                        Lapses = 0,
                        RetentionProbability = 50.0,
                        NextReviewAt = DateTime.UtcNow
                    };

                    await _storageRepo.AddAsync(newItem, cancellationToken);
                    added++;
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        NotifyStorageChanged();
        return added;
    }

    public async Task RemoveFromStorageAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _storageRepo.GetByIdAsync(id, cancellationToken);
        if (item != null)
        {
            await _storageRepo.DeleteAsync(item, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            NotifyStorageChanged();
        }
    }

    public async Task<int> RemoveRangeFromStorageAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var idList = ids.Where(id => id != Guid.Empty).Distinct().ToList();
        if (idList.Count == 0) return 0;

        progress?.Report(new ProgressReport(0, 0, idList.Count, "Bắt đầu xóa khỏi kho lưu trữ...", "Preparing deletion..."));

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            int deletedCount = 0;
            int total = idList.Count;
            var chunks = idList.Chunk(150).ToList();

            foreach (var chunk in chunks)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var count = await _storageRepo.DeleteRangeAsync(chunk, cancellationToken);
                deletedCount += count;

                if (count > 0)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    _unitOfWork.ClearTracker();
                }

                int pct = (int)((double)deletedCount / total * 90);
                progress?.Report(new ProgressReport(
                    pct,
                    deletedCount,
                    total,
                    $"Đang xóa khỏi kho lưu trữ ({deletedCount}/{total})...",
                    $"Removing from storage ({deletedCount}/{total})..."));
            }

            await _unitOfWork.CommitTransactionAsync(cancellationToken);
            NotifyStorageChanged();

            progress?.Report(new ProgressReport(100, deletedCount, total, "Xóa khỏi kho lưu trữ hoàn tất!", "Done."));
            return deletedCount;
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task MarkAsMasteredAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _storageRepo.GetByIdAsync(id, cancellationToken);
        if (item == null) return;

        item.Status = StorageLearningStatus.Mastered;
        item.Repetitions = Math.Max(item.Repetitions, 5);
        item.IntervalDays = Math.Max(item.IntervalDays * 2, 14);
        item.NextReviewAt = DateTime.UtcNow.AddDays(item.IntervalDays);
        item.RetentionProbability = 95.0;
        item.LastReviewedAt = DateTime.UtcNow;
        item.UpdatedAt = DateTime.UtcNow;

        // If it's a word, sync review card if present
        if (item.WordId.HasValue)
        {
            var card = await _reviewRepo.GetByWordIdAsync(item.WordId.Value, cancellationToken);
            if (card != null)
            {
                card.Status = LearningStatus.Mastered;
                card.IntervalDays = item.IntervalDays;
                card.NextReviewAt = item.NextReviewAt;
                card.UpdatedAt = DateTime.UtcNow;
                await _reviewRepo.UpdateAsync(card, cancellationToken);
            }
        }

        await _storageRepo.UpdateAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        NotifyStorageChanged();
    }

    public async Task<int> MarkRangeAsMasteredAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        int count = 0;
        foreach (var id in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = await _storageRepo.GetByIdAsync(id, cancellationToken);
            if (item != null)
            {
                item.Status = StorageLearningStatus.Mastered;
                item.IntervalDays = Math.Max(item.IntervalDays * 2, 14);
                item.NextReviewAt = DateTime.UtcNow.AddDays(item.IntervalDays);
                item.RetentionProbability = 95.0;
                item.UpdatedAt = DateTime.UtcNow;
                await _storageRepo.UpdateAsync(item, cancellationToken);
                count++;
            }
        }
        if (count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            NotifyStorageChanged();
        }
        return count;
    }

    public async Task UpdateStatusAsync(Guid id, StorageLearningStatus newStatus, CancellationToken cancellationToken = default)
    {
        var item = await _storageRepo.GetByIdAsync(id, cancellationToken);
        if (item == null) return;

        item.Status = newStatus;
        if (newStatus == StorageLearningStatus.Weak)
        {
            item.IntervalDays = 1;
            item.NextReviewAt = DateTime.UtcNow;
            item.RetentionProbability = Math.Min(item.RetentionProbability, 40.0);
        }
        else if (newStatus == StorageLearningStatus.Mastered)
        {
            item.IntervalDays = Math.Max(item.IntervalDays, 14);
            item.NextReviewAt = DateTime.UtcNow.AddDays(item.IntervalDays);
            item.RetentionProbability = 95.0;
        }

        item.UpdatedAt = DateTime.UtcNow;
        await _storageRepo.UpdateAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        NotifyStorageChanged();
    }

    public async Task UpdateNoteAsync(Guid id, string? note, CancellationToken cancellationToken = default)
    {
        var item = await _storageRepo.GetByIdAsync(id, cancellationToken);
        if (item == null) return;

        item.Note = note?.Trim();
        item.UpdatedAt = DateTime.UtcNow;
        await _storageRepo.UpdateAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        NotifyStorageChanged();
    }

    public async Task<IReadOnlySet<Guid>> GetStoredWordIdsAsync(CancellationToken cancellationToken = default)
    {
        return await _storageRepo.GetStoredWordIdsAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> GetStoredGrammarRuleIdsAsync(CancellationToken cancellationToken = default)
    {
        return await _storageRepo.GetStoredGrammarRuleIdsAsync(cancellationToken);
    }

    public async Task AutoCheckAndAddToStorageAsync(
        Guid wordId,
        int consecutiveErrors,
        double retentionRate,
        CancellationToken cancellationToken = default)
    {
        if (consecutiveErrors >= 2 || retentionRate < 60.0)
        {
            var reason = consecutiveErrors >= 2
                ? StorageAdditionReason.MultipleErrors
                : StorageAdditionReason.LowRetention;

            await MoveWordToStorageAsync(wordId, reason, null, cancellationToken);
        }
    }

}
