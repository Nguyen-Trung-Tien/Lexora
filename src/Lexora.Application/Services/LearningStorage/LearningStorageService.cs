using Lexora.Application.Common;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Application.SpacedRepetition;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;
using Lexora.Domain.Interfaces;

namespace Lexora.Application.Services;

public partial class LearningStorageService : ILearningStorageService
{
    private static readonly object _eventLock = new();
    private static readonly List<(WeakReference? Target, System.Reflection.MethodInfo Method)> _subscribers = new();

    public static event EventHandler? GlobalStorageChanged
    {
        add
        {
            if (value == null) return;
            lock (_eventLock)
            {
                _subscribers.Add((value.Target != null ? new WeakReference(value.Target) : null, value.Method));
            }
        }
        remove
        {
            if (value == null) return;
            lock (_eventLock)
            {
                for (int i = _subscribers.Count - 1; i >= 0; i--)
                {
                    var target = _subscribers[i].Target != null ? _subscribers[i].Target!.Target : null;
                    if (_subscribers[i].Target != null && target == null)
                    {
                        _subscribers.RemoveAt(i);
                    }
                    else if (target == value.Target && _subscribers[i].Method == value.Method)
                    {
                        _subscribers.RemoveAt(i);
                        break;
                    }
                }
            }
        }
    }

    public event EventHandler? StorageChanged
    {
        add => GlobalStorageChanged += value;
        remove => GlobalStorageChanged -= value;
    }

    public static void NotifyGlobalStorageChanged()
    {
        List<Action> actionsToInvoke = new();
        lock (_eventLock)
        {
            for (int i = _subscribers.Count - 1; i >= 0; i--)
            {
                var target = _subscribers[i].Target != null ? _subscribers[i].Target!.Target : null;
                if (_subscribers[i].Target != null && target == null)
                {
                    _subscribers.RemoveAt(i);
                }
                else
                {
                    var method = _subscribers[i].Method;
                    actionsToInvoke.Add(() =>
                    {
                        try { method.Invoke(target, new object?[] { null, EventArgs.Empty }); } catch { }
                    });
                }
            }
        }

        foreach (var action in actionsToInvoke)
        {
            action();
        }
    }

    private void NotifyStorageChanged()
    {
        NotifyGlobalStorageChanged();
    }

    private readonly ILearningStorageRepository _storageRepo;
    private readonly IVocabularyRepository _vocabRepo;
    private readonly IGrammarRepository _grammarRepo;
    private readonly IReviewRepository _reviewRepo;
    private readonly ISpacedRepetitionEngine _srEngine;
    private readonly ITestService _testService;
    private readonly IUnitOfWork _unitOfWork;

    private static readonly string[] FallbackVocabDistractors =
    {
        "Hành động hoặc hoạt động cụ thể",
        "Trạng thái hoặc điều kiện tồn tại",
        "Tính chất hoặc đặc điểm nổi bật",
        "Đối tượng, sự vật hoặc hiện tượng",
        "Cách thức hoặc phương thức thực hiện"
    };

    private static readonly string[] FallbackGrammarDistractors =
    {
        "S + V + O",
        "S + to be + Adj / Noun",
        "S + modal verb + V-inf",
        "S + have/has + V3/ed",
        "S + Aux + V-ing",
        "It + is + Adj + to V-inf"
    };

    public LearningStorageService(
        ILearningStorageRepository storageRepo,
        IVocabularyRepository vocabRepo,
        IGrammarRepository grammarRepo,
        IReviewRepository reviewRepo,
        ISpacedRepetitionEngine srEngine,
        ITestService testService,
        IUnitOfWork unitOfWork)
    {
        _storageRepo = storageRepo;
        _vocabRepo = vocabRepo;
        _grammarRepo = grammarRepo;
        _reviewRepo = reviewRepo;
        _srEngine = srEngine;
        _testService = testService;
        _unitOfWork = unitOfWork;
    }

    public async Task<StoragePagedResultDto> GetPagedItemsAsync(
        StorageItemType? itemType = null,
        StorageLearningStatus? status = null,
        string? search = null,
        bool? dueTodayOnly = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        int validPage = Math.Max(1, page);
        int validPageSize = Math.Clamp(pageSize, 5, 100);
        int skip = (validPage - 1) * validPageSize;

        if (string.IsNullOrWhiteSpace(search))
        {
            var items = await _storageRepo.GetFilteredPagedAsync(
                itemType, status, null, dueTodayOnly, skip, validPageSize, cancellationToken);
            var totalCount = await _storageRepo.CountFilteredAsync(
                itemType, status, null, dueTodayOnly, cancellationToken);

            var dtos = items.Select(MapToDto).ToList();
            return new StoragePagedResultDto(dtos, totalCount, validPage, validPageSize);
        }

        var allFiltered = await _storageRepo.GetFilteredPagedAsync(
            itemType, status, null, dueTodayOnly, 0, 5000, cancellationToken);

        var ranked = allFiltered
            .Select(MapToDto)
            .Select(dto => (Dto: dto, Score: Lexora.Domain.Common.SearchTextHelper.ScoreMatch(
                search,
                dto.Title,
                (dto.DefinitionOrExplanation, 0.92),
                (dto.Subtitle, 0.85),
                (dto.Note, 0.70))))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Select(x => x.Dto)
            .ToList();

        var pagedDtos = ranked.Skip(skip).Take(validPageSize).ToList();
        return new StoragePagedResultDto(pagedDtos, ranked.Count, validPage, validPageSize);
    }

    public async Task<StorageStatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        var stats = await _storageRepo.GetStatsAsync(cancellationToken);
        return new StorageStatisticsDto(
            stats.Total,
            stats.VocabCount,
            stats.GrammarCount,
            stats.NewCount,
            stats.LearningCount,
            stats.WeakCount,
            stats.MasteredCount,
            stats.DueTodayCount,
            stats.AvgRetention
        );
    }

    public async Task<LearningStorageItemDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _storageRepo.GetWithDetailsAsync(id, cancellationToken);
        return item != null ? MapToDto(item) : null;
    }

    public async Task<LearningStorageItemDto?> GetByWordIdAsync(Guid wordId, CancellationToken cancellationToken = default)
    {
        var item = await _storageRepo.GetByWordIdAsync(wordId, cancellationToken);
        return item != null ? MapToDto(item) : null;
    }

    public async Task<LearningStorageItemDto?> GetByGrammarRuleIdAsync(Guid grammarRuleId, CancellationToken cancellationToken = default)
    {
        var item = await _storageRepo.GetByGrammarRuleIdAsync(grammarRuleId, cancellationToken);
        return item != null ? MapToDto(item) : null;
    }

    public async Task<LearningStorageItemDto> MoveWordToStorageAsync(
        Guid wordId,
        StorageAdditionReason reason = StorageAdditionReason.Manual,
        string? note = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await _storageRepo.GetByWordIdAsync(wordId, cancellationToken);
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
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            NotifyStorageChanged();
            return MapToDto(existing);
        }

        var word = await _vocabRepo.GetWithDetailsAsync(wordId, cancellationToken)
                   ?? throw new InvalidOperationException($"Word with ID {wordId} was not found.");

        var card = word.ReviewCard;
        var initialStatus = (reason == StorageAdditionReason.MultipleErrors || reason == StorageAdditionReason.Lapsed)
            ? StorageLearningStatus.Weak
            : StorageLearningStatus.Learning;
        double initialRetention = 50.0;

        if (card != null)
        {
            if (card.Lapses > 0 || card.Status == LearningStatus.NotRemembered || reason == StorageAdditionReason.MultipleErrors)
            {
                initialStatus = StorageLearningStatus.Weak;
            }
            else if (card.Status == LearningStatus.Mastered && reason == StorageAdditionReason.Manual)
            {
                initialStatus = StorageLearningStatus.Mastered;
            }
            initialRetention = _srEngine.CalculateRetentionProbability(card);
        }

        var newItem = new LearningStorageItem
        {
            ItemType = StorageItemType.Vocabulary,
            WordId = word.Id,
            Status = initialStatus,
            ReasonAdded = reason,
            Note = note?.Trim(),
            EaseFactor = card?.EaseFactor ?? 2.5,
            IntervalDays = card?.IntervalDays > 0 ? card.IntervalDays : 1,
            Repetitions = card?.Repetitions ?? 0,
            Lapses = card?.Lapses ?? 0,
            RetentionProbability = initialRetention,
            NextReviewAt = card?.NextReviewAt ?? DateTime.UtcNow,
            LastReviewedAt = card?.LastReviewedAt
        };

        await _storageRepo.AddAsync(newItem, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _storageRepo.GetWithDetailsAsync(newItem.Id, cancellationToken);
        var resultDto = MapToDto(saved ?? newItem);

        NotifyStorageChanged();
        return resultDto;
    }

    public async Task<LearningStorageItemDto> MoveGrammarToStorageAsync(
        Guid grammarRuleId,
        StorageAdditionReason reason = StorageAdditionReason.Manual,
        string? note = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await _storageRepo.GetByGrammarRuleIdAsync(grammarRuleId, cancellationToken);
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
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            NotifyStorageChanged();
            return MapToDto(existing);
        }

        var rule = await _grammarRepo.GetWithExamplesAsync(grammarRuleId, cancellationToken)
                   ?? throw new InvalidOperationException($"Grammar rule with ID {grammarRuleId} was not found.");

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
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _storageRepo.GetWithDetailsAsync(newItem.Id, cancellationToken);
        var resultDto = MapToDto(saved ?? newItem);

        NotifyStorageChanged();
        return resultDto;
    }

    public async Task<int> MoveWordsToStorageAsync(
        IEnumerable<Guid> wordIds,
        StorageAdditionReason reason = StorageAdditionReason.Manual,
        string? note = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wordIds);
        var idList = wordIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (idList.Count == 0) return 0;

        int added = 0;
        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var id in idList)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var existing = await _storageRepo.GetByWordIdAsync(id, cancellationToken);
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
                    var word = await _vocabRepo.GetWithDetailsAsync(id, cancellationToken);
                    if (word == null) continue;

                    var card = await _reviewRepo.GetByWordIdAsync(id, cancellationToken);

                    var newItem = new LearningStorageItem
                    {
                        ItemType = StorageItemType.Vocabulary,
                        WordId = word.Id,
                        Status = reason == StorageAdditionReason.MultipleErrors ? StorageLearningStatus.Weak : StorageLearningStatus.Learning,
                        ReasonAdded = reason,
                        Note = note?.Trim(),
                        EaseFactor = card?.EaseFactor ?? 2.5,
                        IntervalDays = card?.IntervalDays ?? 1,
                        Repetitions = card?.Repetitions ?? 0,
                        Lapses = card?.Lapses ?? 0,
                        RetentionProbability = 50.0,
                        NextReviewAt = DateTime.UtcNow,
                        LastReviewedAt = card?.LastReviewedAt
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

    private LearningStorageItemDto MapToDto(LearningStorageItem item) => item.ToDto(_srEngine);

    private WordDto MapWordToDto(Word w) => w.ToDto(_srEngine);

    private static GrammarRuleDto MapGrammarToDto(GrammarRule r) => r.ToDto();
}
