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
    public async Task<IReadOnlyList<StoragePracticeQuestionDto>> GeneratePracticeAsync(
        StorageItemType itemType,
        int limit = 15,
        bool prioritizeWeak = true,
        CancellationToken cancellationToken = default)
    {
        var items = await _storageRepo.GetItemsForPracticeAsync(itemType, limit, prioritizeWeak, cancellationToken);
        if (items.Count == 0) return Array.Empty<StoragePracticeQuestionDto>();

        var questions = new List<StoragePracticeQuestionDto>();

        if (itemType == StorageItemType.Vocabulary)
        {
            // Load distractor definitions
            var allWords = await _vocabRepo.SearchAsync(take: 100, cancellationToken: cancellationToken) ?? Array.Empty<Word>();
            var distractorPool = allWords
                .SelectMany(w => w?.Meanings ?? Enumerable.Empty<WordMeaning>())
                .Select(m => m?.DefinitionVi)
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Select(d => d!)
                .Distinct()
                .ToList();

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var word = item.Word;
                if (word == null) continue;

                var meaning = word.Meanings.FirstOrDefault();
                string correctAnswer = meaning?.DefinitionVi ?? "Định nghĩa";
                string prompt = $"What is the Vietnamese meaning of \"{word.Term}\"?";
                string subPrompt = $"{word.PhoneticUs ?? word.PhoneticUk} • {word.PrimaryPartOfSpeech}";

                var options = new List<string> { correctAnswer };
                var distractors = distractorPool
                    .Where(d => !d.Equals(correctAnswer, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(_ => Random.Shared.Next())
                    .Take(3)
                    .ToList();
                options.AddRange(distractors);

                if (options.Count < 4)
                {
                    foreach (var fallback in FallbackVocabDistractors)
                    {
                        if (options.Count >= 4) break;
                        if (!options.Any(o => o.Equals(fallback, StringComparison.OrdinalIgnoreCase)))
                        {
                            options.Add(fallback);
                        }
                    }
                }

                var shuffled = options.Distinct().OrderBy(_ => Random.Shared.Next()).ToList();
                var explanation = $"{word.Term}: {correctAnswer}";
                if (meaning?.Examples.FirstOrDefault() is { } ex)
                {
                    explanation += $"\nVí dụ: {ex.SentenceEn} ({ex.SentenceVi})";
                }

                questions.Add(new StoragePracticeQuestionDto(
                    item.Id,
                    StorageItemType.Vocabulary,
                    word.Id,
                    i + 1,
                    prompt,
                    subPrompt,
                    word.AudioUsPath ?? word.AudioUkPath,
                    correctAnswer,
                    shuffled,
                    explanation,
                    Word: MapWordToDto(word)
                ));
            }
        }
        else
        {
            // Grammar Practice
            var allRules = await _grammarRepo.GetAllAsync(cancellationToken);
            var allStructures = allRules.Select(r => r.Structure).Distinct().ToList();

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var rule = item.GrammarRule;
                if (rule == null) continue;

                var example = rule.Examples.FirstOrDefault();
                string prompt;
                string? subPrompt;
                string correctAnswer = rule.Structure;

                if (example != null && !string.IsNullOrWhiteSpace(example.SentenceEn))
                {
                    prompt = $"Which grammar formula applies to:\n\"{example.SentenceEn}\"?";
                    subPrompt = $"Ý nghĩa: {example.SentenceVi}";
                }
                else
                {
                    prompt = $"What is the correct structure for \"{rule.Title}\"?";
                    subPrompt = $"Target level: {rule.Level} • Exam: {rule.ExamTarget}";
                }

                var options = new List<string> { correctAnswer };
                var distractors = allStructures
                    .Where(s => !s.Equals(correctAnswer, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(_ => Random.Shared.Next())
                    .Take(3)
                    .ToList();
                options.AddRange(distractors);

                if (options.Count < 4)
                {
                    foreach (var fallback in FallbackGrammarDistractors)
                    {
                        if (options.Count >= 4) break;
                        if (!options.Any(o => o.Equals(fallback, StringComparison.OrdinalIgnoreCase)))
                        {
                            options.Add(fallback);
                        }
                    }
                }

                var shuffled = options.Distinct().OrderBy(_ => Random.Shared.Next()).ToList();
                var explanation = $"{rule.Title}: {rule.Structure}\nGiải thích: {rule.ExplanationVi}";

                questions.Add(new StoragePracticeQuestionDto(
                    item.Id,
                    StorageItemType.Grammar,
                    rule.Id,
                    i + 1,
                    prompt,
                    subPrompt,
                    null,
                    correctAnswer,
                    shuffled,
                    explanation,
                    GrammarRule: MapGrammarToDto(rule)
                ));
            }
        }

        return questions;
    }

    public async Task<StoragePracticeResultDto> EvaluatePracticeAsync(
        IReadOnlyList<StoragePracticeQuestionDto> questions,
        IReadOnlyList<StoragePracticeSubmissionDto> answers,
        CancellationToken cancellationToken = default)
    {
        int correct = 0;
        int incorrect = 0;
        var evaluatedQuestions = new List<StoragePracticeQuestionDto>();

        foreach (var q in questions)
        {
            var submission = answers.FirstOrDefault(a => a.StorageItemId == q.StorageItemId);
            string userAns = submission?.SelectedAnswer?.Trim() ?? string.Empty;
            bool isCorrect = string.Equals(userAns, q.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase);

            if (isCorrect) correct++;
            else incorrect++;

            evaluatedQuestions.Add(q with
            {
                UserAnswer = userAns,
                IsCorrect = isCorrect
            });

            // Update Storage Item learning progress
            var item = await _storageRepo.GetByIdAsync(q.StorageItemId, cancellationToken);
            if (item != null)
            {
                item.LastReviewedAt = DateTime.UtcNow;
                item.UpdatedAt = DateTime.UtcNow;

                if (isCorrect)
                {
                    item.CorrectCount++;
                    item.Repetitions++;
                    // Status transition
                    if (item.Status == StorageLearningStatus.Weak && item.CorrectCount >= 2)
                    {
                        item.Status = StorageLearningStatus.Learning;
                    }
                    else if (item.Status == StorageLearningStatus.Learning && item.Repetitions >= 4)
                    {
                        item.Status = StorageLearningStatus.Mastered;
                    }

                    // SM-2 interval progression
                    item.IntervalDays = item.Repetitions switch
                    {
                        1 => 1,
                        2 => 3,
                        3 => 6,
                        _ => Math.Max(1, (int)Math.Round(item.IntervalDays * item.EaseFactor))
                    };
                    item.NextReviewAt = DateTime.UtcNow.AddDays(item.IntervalDays);
                    item.RetentionProbability = Math.Min(100.0, item.RetentionProbability + 15.0);
                }
                else
                {
                    item.IncorrectCount++;
                    item.Lapses++;
                    item.Repetitions = 0;
                    item.Status = StorageLearningStatus.Weak; // demote to Weak immediately
                    item.EaseFactor = Math.Max(1.3, Math.Round(item.EaseFactor - 0.20, 2)); // Ease factor floor 1.3 invariant
                    item.IntervalDays = 1;
                    item.NextReviewAt = DateTime.UtcNow; // Review due immediately
                    item.RetentionProbability = Math.Max(10.0, item.RetentionProbability - 25.0);
                }

                await _storageRepo.UpdateAsync(item, cancellationToken);

                // If Vocabulary, sync with Word ReviewCard as well
                if (item.WordId.HasValue)
                {
                    var card = await _reviewRepo.GetByWordIdAsync(item.WordId.Value, cancellationToken);
                    if (card != null)
                    {
                        card.TotalReviews++;
                        if (isCorrect)
                        {
                            card.CorrectReviews++;
                            card.Repetitions++;
                            if (card.Repetitions >= 5) card.Status = LearningStatus.Mastered;
                            else card.Status = LearningStatus.Remembered;
                            card.IntervalDays = item.IntervalDays;
                            card.NextReviewAt = item.NextReviewAt;
                        }
                        else
                        {
                            card.Lapses++;
                            card.Repetitions = 0;
                            card.Status = LearningStatus.NotRemembered;
                            card.EaseFactor = Math.Max(1.3, card.EaseFactor - 0.20);
                            card.IntervalDays = 1;
                            card.NextReviewAt = DateTime.UtcNow;
                        }
                        card.LastReviewedAt = DateTime.UtcNow;
                        card.UpdatedAt = DateTime.UtcNow;
                        await _reviewRepo.UpdateAsync(card, cancellationToken);

                        var studyLog = new StudyLog
                        {
                            ReviewCardId = card.Id,
                            Rating = isCorrect ? ReviewRating.Good : ReviewRating.Again,
                            ResponseTimeMs = submission?.ResponseTimeMs ?? 0,
                            ResultingStatus = card.Status,
                            ResultingIntervalDays = card.IntervalDays,
                            CreatedAt = DateTime.UtcNow
                        };
                        _reviewRepo.AddStudyLog(studyLog);
                    }
                }
            }
        }

        await _reviewRepo.UpdateStreakAsync(DateOnly.FromDateTime(DateTime.Now), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        int total = evaluatedQuestions.Count;
        double scorePercent = total > 0 ? Math.Round((double)correct / total * 100.0, 1) : 0.0;

        return new StoragePracticeResultDto(
            total,
            correct,
            incorrect,
            scorePercent,
            evaluatedQuestions
        );
    }

    public async Task<TestSessionDto> GenerateStorageTestAsync(
        int questionCount = 10,
        StorageItemType? itemType = null,
        bool prioritizeWeak = true,
        CancellationToken cancellationToken = default)
    {
        var testItems = await _storageRepo.GetItemsForTestAsync(itemType, questionCount, prioritizeWeak, cancellationToken);
        if (testItems.Count == 0)
        {
            throw new InvalidOperationException("No items available in Learning Storage to generate a test.");
        }

        var wordIds = testItems.Where(x => x.WordId.HasValue).Select(x => x.WordId!.Value).ToList();
        if (wordIds.Count > 0)
        {
            var config = new TestConfigurationDto(
                QuestionCount: Math.Min(questionCount, wordIds.Count),
                CustomWordIds: wordIds,
                WeakWordsOnly: false
            );
            return await _testService.GenerateTestAsync(config, cancellationToken);
        }

        throw new InvalidOperationException("No suitable words found in Storage for test generation.");
    }
}
