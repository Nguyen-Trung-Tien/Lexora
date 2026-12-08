using System.Text.Json;
using Lexora.Application.DTOs.Learning;
using Lexora.Application.DTOs.Test;
using Lexora.Application.Interfaces.Learning;
using Lexora.Application.Interfaces.Security;
using Lexora.Application.Interfaces.Test;
using Lexora.Domain.Common;
using Lexora.Domain.Enums;
using Lexora.Domain.Interfaces;

namespace Lexora.Application.Services.Test;

public sealed class ExamSimulationService : IExamSimulationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IVocabularyRepository _vocabularyRepository;
    private readonly IFileSystemGuard _fileSystemGuard;
    private readonly IClosedLoopService _closedLoopService;
    private readonly string _checkpointDirectory;

    public ExamSimulationService(
        IVocabularyRepository vocabularyRepository,
        IFileSystemGuard fileSystemGuard,
        IClosedLoopService closedLoopService,
        string? checkpointDirectory = null)
    {
        _vocabularyRepository = vocabularyRepository ?? throw new ArgumentNullException(nameof(vocabularyRepository));
        _fileSystemGuard = fileSystemGuard ?? throw new ArgumentNullException(nameof(fileSystemGuard));
        _closedLoopService = closedLoopService ?? throw new ArgumentNullException(nameof(closedLoopService));
        _checkpointDirectory = Path.GetFullPath(checkpointDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Lexora",
            "checkpoints"));
    }

    public async Task<Result<ExamSimulationSessionDto, AppError>> StartExamAsync(
        ExamSimulationConfigDto config,
        CancellationToken cancellationToken = default)
    {
        if (config is null || config.QuestionCount <= 0 || config.DurationMinutes <= 0)
        {
            return Result<ExamSimulationSessionDto, AppError>.Failure(AppError.Create(ErrorCodes.ValidationInvalidFormat));
        }

        var candidates = await _vocabularyRepository.SearchAsync(
            level: config.TargetLevel,
            topicId: config.TopicId,
            examType: config.ExamType,
            take: Math.Max(40, config.QuestionCount * 3),
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (candidates.Count < 4)
        {
            candidates = await _vocabularyRepository.SearchAsync(
                take: Math.Max(40, config.QuestionCount * 3),
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        var validWords = candidates
            .Where(w => w.Meanings != null && w.Meanings.Count > 0)
            .ToList();

        if (validWords.Count < 2)
        {
            return Result<ExamSimulationSessionDto, AppError>.Failure(AppError.Create(ErrorCodes.ExamNoQuestionsAvailable));
        }

        var rng = Random.Shared;
        var selected = validWords.OrderBy(_ => rng.Next()).Take(config.QuestionCount).ToList();
        var allMeanings = validWords
            .Select(w => w.Meanings.First().DefinitionVi)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .ToList();

        var questions = new List<ExamSimulationQuestionDto>(selected.Count);
        foreach (var word in selected)
        {
            var correctMeaning = word.Meanings.First().DefinitionVi;
            var distractors = allMeanings
                .Where(m => !string.Equals(m, correctMeaning, StringComparison.OrdinalIgnoreCase))
                .OrderBy(_ => rng.Next())
                .Take(3)
                .ToList();

            var options = new List<string>(distractors) { correctMeaning };
            options = options.OrderBy(_ => rng.Next()).ToList();
            int correctIdx = options.IndexOf(correctMeaning);

            var topicNames = word.WordTopics?
                .Select(wt => wt.Topic?.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Cast<string>()
                .Distinct()
                .ToList() ?? new List<string>();

            if (topicNames.Count == 0)
            {
                topicNames.Add("General");
            }

            questions.Add(new ExamSimulationQuestionDto(
                word.Id,
                word.Term,
                word.PhoneticUk ?? word.PhoneticUs,
                word.Level,
                topicNames,
                options,
                correctIdx));
        }

        var session = new ExamSimulationSessionDto(
            Guid.NewGuid(),
            config.ExamType,
            config.DurationMinutes * 60,
            DateTime.UtcNow,
            questions);

        return Result<ExamSimulationSessionDto, AppError>.Success(session);
    }

    public async Task<Result<bool, AppError>> SaveCheckpointAsync(
        ExamCheckpointDto checkpoint,
        CancellationToken cancellationToken = default)
    {
        if (checkpoint is null || checkpoint.SessionId == Guid.Empty)
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput));
        }

        var writeCheck = _fileSystemGuard.ValidateDirectoryWriteAccess(_checkpointDirectory);
        if (writeCheck.IsFailure)
        {
            return Result<bool, AppError>.Failure(writeCheck.Error);
        }

        var pathResult = _fileSystemGuard.ResolveSafePath(_checkpointDirectory, $"exam_{checkpoint.SessionId:N}.json");
        if (pathResult.IsFailure)
        {
            return Result<bool, AppError>.Failure(pathResult.Error);
        }

        var targetPath = pathResult.Value;
        var tempPath = targetPath + $".{Guid.NewGuid():N}.tmp";

        try
        {
            var json = JsonSerializer.Serialize(checkpoint with { SavedAtUtc = DateTime.UtcNow }, JsonOptions);
            await File.WriteAllTextAsync(tempPath, json, cancellationToken).ConfigureAwait(false);
            File.Move(tempPath, targetPath, overwrite: true);
            return Result<bool, AppError>.Success(true);
        }
        catch (OperationCanceledException)
        {
            TryDeleteFile(tempPath);
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.InternalTaskCancelled));
        }
        catch (UnauthorizedAccessException)
        {
            TryDeleteFile(tempPath);
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.OsPermWriteDenied));
        }
        catch (IOException)
        {
            TryDeleteFile(tempPath);
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.IoFileLocked));
        }
    }

    public async Task<Result<ExamCheckpointDto?, AppError>> TryRecoverLatestCheckpointAsync(
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_checkpointDirectory))
        {
            return Result<ExamCheckpointDto?, AppError>.Success(null);
        }

        var latestFile = new DirectoryInfo(_checkpointDirectory)
            .GetFiles("exam_*.json")
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .FirstOrDefault();

        if (latestFile == null)
        {
            return Result<ExamCheckpointDto?, AppError>.Success(null);
        }

        var safeCheck = _fileSystemGuard.ResolveSafePath(_checkpointDirectory, latestFile.Name);
        if (safeCheck.IsFailure)
        {
            return Result<ExamCheckpointDto?, AppError>.Failure(safeCheck.Error);
        }

        try
        {
            var json = await File.ReadAllTextAsync(safeCheck.Value, cancellationToken).ConfigureAwait(false);
            var checkpoint = JsonSerializer.Deserialize<ExamCheckpointDto>(json, JsonOptions);
            if (checkpoint == null || checkpoint.SessionId == Guid.Empty)
            {
                return Result<ExamCheckpointDto?, AppError>.Failure(AppError.Create(ErrorCodes.ExamCheckpointCorrupted));
            }
            return Result<ExamCheckpointDto?, AppError>.Success(checkpoint);
        }
        catch (OperationCanceledException)
        {
            return Result<ExamCheckpointDto?, AppError>.Failure(AppError.Create(ErrorCodes.InternalTaskCancelled));
        }
        catch (JsonException)
        {
            return Result<ExamCheckpointDto?, AppError>.Failure(AppError.Create(ErrorCodes.ExamCheckpointCorrupted));
        }
        catch (IOException)
        {
            return Result<ExamCheckpointDto?, AppError>.Failure(AppError.Create(ErrorCodes.IoFileLocked));
        }
    }

    public async Task<Result<ExamSimulationResultDto, AppError>> CompleteExamAsync(
        ExamCheckpointDto finalState,
        int totalDurationSeconds,
        CancellationToken cancellationToken = default)
    {
        if (finalState is null || finalState.Questions.Count == 0)
        {
            return Result<ExamSimulationResultDto, AppError>.Failure(AppError.Create(ErrorCodes.ExamSessionNotFound));
        }

        int correctCount = 0;
        var weakWordIds = new List<Guid>();
        var topicStats = new Dictionary<string, (int Total, int Incorrect)>(StringComparer.OrdinalIgnoreCase);
        var cefrStats = new Dictionary<CefrLevel, (int Total, int Incorrect)>();

        for (int i = 0; i < finalState.Questions.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var q = finalState.Questions[i];
            bool isCorrect = finalState.SelectedAnswers.TryGetValue(i, out int selectedIdx) &&
                             selectedIdx == q.CorrectOptionIndex;

            if (isCorrect)
            {
                correctCount++;
            }
            else
            {
                weakWordIds.Add(q.WordId);
                await _closedLoopService.RecordMistakeAsync(new LearningSignalInputDto(
                    SourceModule: "ExamSimulation",
                    TargetEntityType: "Word",
                    TargetEntityId: q.WordId,
                    Severity: 2,
                    ReasonCode: $"EXAM_{finalState.ExamType}_INCORRECT",
                    EnqueueToSmartReview: true,
                    EnqueueToLearningStorage: false), cancellationToken).ConfigureAwait(false);
            }

            foreach (var topic in q.Topics)
            {
                var current = topicStats.GetValueOrDefault(topic);
                topicStats[topic] = (current.Total + 1, current.Incorrect + (isCorrect ? 0 : 1));
            }

            var cefrCurrent = cefrStats.GetValueOrDefault(q.Level);
            cefrStats[q.Level] = (cefrCurrent.Total + 1, cefrCurrent.Incorrect + (isCorrect ? 0 : 1));
        }

        var topicWeaknesses = topicStats
            .Select(kvp => new TopicWeaknessDto(
                kvp.Key,
                kvp.Value.Total,
                kvp.Value.Incorrect,
                Math.Round((double)(kvp.Value.Total - kvp.Value.Incorrect) / kvp.Value.Total * 100.0, 1)))
            .OrderBy(t => t.AccuracyPercent)
            .ToList();

        var cefrWeaknesses = cefrStats
            .Select(kvp => new CefrWeaknessDto(
                kvp.Key,
                kvp.Value.Total,
                kvp.Value.Incorrect,
                Math.Round((double)(kvp.Value.Total - kvp.Value.Incorrect) / kvp.Value.Total * 100.0, 1)))
            .OrderBy(c => c.AccuracyPercent)
            .ToList();

        await DiscardCheckpointAsync(finalState.SessionId, cancellationToken).ConfigureAwait(false);

        int elapsed = Math.Max(0, totalDurationSeconds - finalState.RemainingSeconds);
        double scorePercent = Math.Round((double)correctCount / finalState.Questions.Count * 100.0, 1);

        return Result<ExamSimulationResultDto, AppError>.Success(new ExamSimulationResultDto(
            finalState.SessionId,
            finalState.ExamType,
            finalState.Questions.Count,
            correctCount,
            scorePercent,
            elapsed,
            topicWeaknesses,
            cefrWeaknesses,
            weakWordIds));
    }

    public Task<Result<bool, AppError>> DiscardCheckpointAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (sessionId == Guid.Empty)
        {
            return Task.FromResult(Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput)));
        }

        var pathResult = _fileSystemGuard.ResolveSafePath(_checkpointDirectory, $"exam_{sessionId:N}.json");
        if (pathResult.IsFailure)
        {
            return Task.FromResult(Result<bool, AppError>.Failure(pathResult.Error));
        }

        TryDeleteFile(pathResult.Value);
        return Task.FromResult(Result<bool, AppError>.Success(true));
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // Ignore cleanup errors
        }
    }
}
