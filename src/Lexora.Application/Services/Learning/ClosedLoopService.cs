using System.Text.Json;
using Lexora.Application.DTOs.Learning;
using Lexora.Application.Interfaces.Learning;
using Lexora.Domain.Common;
using Lexora.Domain.Entities;
using Lexora.Domain.Entities.Learning;
using Lexora.Domain.Enums;
using Lexora.Domain.Interfaces;

namespace Lexora.Application.Services.Learning;

/// <summary>
/// Implements the v2.0 Closed-Loop Learning Engine with atomic UnitOfWork commits.
/// </summary>
public sealed class ClosedLoopService : IClosedLoopService
{
    private readonly ILearningSignalRepository _signalRepository;
    private readonly IReviewRepository _reviewRepository;
    private readonly IVocabularyRepository _vocabularyRepository;
    private readonly ILearningStorageRepository _storageRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ClosedLoopService(
        ILearningSignalRepository signalRepository,
        IReviewRepository reviewRepository,
        IVocabularyRepository vocabularyRepository,
        ILearningStorageRepository storageRepository,
        IUnitOfWork unitOfWork)
    {
        _signalRepository = signalRepository ?? throw new ArgumentNullException(nameof(signalRepository));
        _reviewRepository = reviewRepository ?? throw new ArgumentNullException(nameof(reviewRepository));
        _vocabularyRepository = vocabularyRepository ?? throw new ArgumentNullException(nameof(vocabularyRepository));
        _storageRepository = storageRepository ?? throw new ArgumentNullException(nameof(storageRepository));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<Result<ClosedLoopOutcomeDto, AppError>> RecordMistakeAsync(
        LearningSignalInputDto input,
        CancellationToken cancellationToken = default)
    {
        if (input is null || string.IsNullOrWhiteSpace(input.SourceModule) ||
            string.IsNullOrWhiteSpace(input.TargetEntityType) || input.TargetEntityId == Guid.Empty)
        {
            return Result<ClosedLoopOutcomeDto, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput));
        }

        var now = DateTime.UtcNow;
        var sevenDaysAgo = now.AddDays(-7);

        var detailPayload = JsonSerializer.Serialize(new
        {
            reasonCode = input.ReasonCode ?? "MISTAKE",
            dictationScorePercent = input.DictationScorePercent
        });

        var signal = new LearningSignal
        {
            SourceModule = input.SourceModule.Trim(),
            TargetEntityType = input.TargetEntityType.Trim(),
            TargetEntityId = input.TargetEntityId,
            Severity = Math.Clamp(input.Severity, 1, 5),
            DetailJson = detailPayload,
            IsResolved = false,
            CreatedAtUtc = now
        };

        await _signalRepository.AddAsync(signal, cancellationToken).ConfigureAwait(false);

        var priorSignals = await _signalRepository.CountUnresolvedSignalsAsync(
            signal.TargetEntityType,
            signal.TargetEntityId,
            sevenDaysAgo,
            cancellationToken).ConfigureAwait(false);

        var recentErrorCount = priorSignals + 1;
        bool isAtRisk = false;
        bool queuedForSmartReview = false;
        bool addedToStorage = false;

        if (string.Equals(signal.TargetEntityType, "Word", StringComparison.OrdinalIgnoreCase))
        {
            var card = await _reviewRepository.GetByWordIdAsync(input.TargetEntityId, cancellationToken).ConfigureAwait(false);
            if (card != null)
            {
                bool dictationBelowThreshold = input.DictationScorePercent.HasValue && input.DictationScorePercent.Value < 70.0;
                bool shouldPromote = recentErrorCount >= 2 || dictationBelowThreshold || card.IsLeech || card.Lapses >= 4;

                card.ConsecutiveCleanRecalls = 0;

                if (shouldPromote)
                {
                    card.IsAtRisk = true;
                }

                if (input.EnqueueToSmartReview)
                {
                    card.NextReviewAt = now;
                    if (card.Status == LearningStatus.Mastered)
                    {
                        card.Status = LearningStatus.Learning;
                    }
                    queuedForSmartReview = true;
                }

                isAtRisk = card.IsAtRisk;
                await _reviewRepository.UpdateAsync(card, cancellationToken).ConfigureAwait(false);
            }

            if (input.EnqueueToLearningStorage)
            {
                var existingStorage = await _storageRepository.GetByWordIdAsync(input.TargetEntityId, cancellationToken).ConfigureAwait(false);
                if (existingStorage == null)
                {
                    var item = new LearningStorageItem
                    {
                        ItemType = StorageItemType.Vocabulary,
                        WordId = input.TargetEntityId,
                        Status = StorageLearningStatus.Weak,
                        ReasonAdded = input.DictationScorePercent is < 70.0
                            ? StorageAdditionReason.LowRetention
                            : StorageAdditionReason.MultipleErrors,
                        IncorrectCount = 1,
                        NextReviewAt = now
                    };
                    await _storageRepository.AddAsync(item, cancellationToken).ConfigureAwait(false);
                    addedToStorage = true;
                }
                else
                {
                    existingStorage.IncorrectCount += 1;
                    existingStorage.Status = StorageLearningStatus.Weak;
                    existingStorage.NextReviewAt = now;
                    await _storageRepository.UpdateAsync(existingStorage, cancellationToken).ConfigureAwait(false);
                    addedToStorage = true;
                }
            }
        }
        else if (string.Equals(signal.TargetEntityType, "GrammarRule", StringComparison.OrdinalIgnoreCase) && input.EnqueueToLearningStorage)
        {
            var existingStorage = await _storageRepository.GetByGrammarRuleIdAsync(input.TargetEntityId, cancellationToken).ConfigureAwait(false);
            if (existingStorage == null)
            {
                var item = new LearningStorageItem
                {
                    ItemType = StorageItemType.Grammar,
                    GrammarRuleId = input.TargetEntityId,
                    Status = StorageLearningStatus.Weak,
                    ReasonAdded = StorageAdditionReason.MultipleErrors,
                    IncorrectCount = 1,
                    NextReviewAt = now
                };
                await _storageRepository.AddAsync(item, cancellationToken).ConfigureAwait(false);
                addedToStorage = true;
            }
            else
            {
                existingStorage.IncorrectCount += 1;
                existingStorage.Status = StorageLearningStatus.Weak;
                existingStorage.NextReviewAt = now;
                await _storageRepository.UpdateAsync(existingStorage, cancellationToken).ConfigureAwait(false);
                addedToStorage = true;
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<ClosedLoopOutcomeDto, AppError>.Success(new ClosedLoopOutcomeDto(
            signal.Id,
            signal.TargetEntityId,
            isAtRisk,
            queuedForSmartReview,
            addedToStorage,
            recentErrorCount));
    }

    public async Task<Result<bool, AppError>> RecordCleanRecallAsync(
        Guid wordId,
        CancellationToken cancellationToken = default)
    {
        if (wordId == Guid.Empty)
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput));
        }

        var card = await _reviewRepository.GetByWordIdAsync(wordId, cancellationToken).ConfigureAwait(false);
        if (card == null)
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.SrsCardNotFoundCode));
        }

        card.ConsecutiveCleanRecalls += 1;
        if (card.IsAtRisk && card.ConsecutiveCleanRecalls >= 2)
        {
            card.IsAtRisk = false;

            var recentSignals = await _signalRepository.GetRecentSignalsForTargetAsync(
                "Word",
                wordId,
                DateTime.UtcNow.AddDays(-30),
                cancellationToken).ConfigureAwait(false);

            foreach (var sig in recentSignals.Where(s => !s.IsResolved))
            {
                sig.IsResolved = true;
                await _signalRepository.UpdateAsync(sig, cancellationToken).ConfigureAwait(false);
            }
        }

        await _reviewRepository.UpdateAsync(card, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<bool, AppError>.Success(!card.IsAtRisk);
    }

    public async Task<Result<IReadOnlyList<AtRiskItemDto>, AppError>> GetAtRiskItemsAsync(
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var difficult = await _reviewRepository.GetDifficultCardsAsync(Math.Max(1, limit * 2), cancellationToken).ConfigureAwait(false);
        var atRiskCards = difficult.Where(c => c.IsAtRisk || c.IsLeech).Take(limit).ToList();

        if (atRiskCards.Count == 0)
        {
            return Result<IReadOnlyList<AtRiskItemDto>, AppError>.Success(Array.Empty<AtRiskItemDto>());
        }

        var wordIds = atRiskCards.Select(c => c.WordId).Distinct().ToList();
        var words = await _vocabularyRepository.GetByIdsWithDetailsAsync(wordIds, cancellationToken).ConfigureAwait(false);
        var wordMap = words.ToDictionary(w => w.Id);

        var items = atRiskCards
            .Where(c => wordMap.ContainsKey(c.WordId))
            .Select(c =>
            {
                var w = wordMap[c.WordId];
                return new AtRiskItemDto(
                    w.Id,
                    c.Id,
                    w.Term,
                    w.PhoneticUk ?? w.PhoneticUs,
                    c.Lapses,
                    c.IsLeech,
                    c.ConsecutiveCleanRecalls,
                    c.NextReviewAt,
                    w.Meanings?.FirstOrDefault()?.DefinitionVi);
            })
            .ToList();

        return Result<IReadOnlyList<AtRiskItemDto>, AppError>.Success(items);
    }
}
