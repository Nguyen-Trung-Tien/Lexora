using Lexora.Domain.Enums;

namespace Lexora.Application.DTOs.Test;

public sealed record ExamSimulationConfigDto(
    ExamType ExamType,
    int QuestionCount = 20,
    int DurationMinutes = 15,
    CefrLevel? TargetLevel = null,
    Guid? TopicId = null);

public sealed record ExamSimulationQuestionDto(
    Guid WordId,
    string Term,
    string? Phonetic,
    CefrLevel Level,
    IReadOnlyList<string> Topics,
    IReadOnlyList<string> Options,
    int CorrectOptionIndex);

public sealed record ExamSimulationSessionDto(
    Guid SessionId,
    ExamType ExamType,
    int DurationSeconds,
    DateTime StartedAtUtc,
    IReadOnlyList<ExamSimulationQuestionDto> Questions);

public sealed record ExamCheckpointDto(
    Guid SessionId,
    ExamType ExamType,
    int RemainingSeconds,
    int CurrentQuestionIndex,
    DateTime SavedAtUtc,
    IReadOnlyList<ExamSimulationQuestionDto> Questions,
    Dictionary<int, int> SelectedAnswers);

public sealed record TopicWeaknessDto(
    string TopicName,
    int TotalQuestions,
    int IncorrectCount,
    double AccuracyPercent);

public sealed record CefrWeaknessDto(
    CefrLevel Level,
    int TotalQuestions,
    int IncorrectCount,
    double AccuracyPercent);

public sealed record ExamSimulationResultDto(
    Guid SessionId,
    ExamType ExamType,
    int TotalQuestions,
    int CorrectCount,
    double ScorePercent,
    int ElapsedSeconds,
    IReadOnlyList<TopicWeaknessDto> TopicWeaknesses,
    IReadOnlyList<CefrWeaknessDto> CefrWeaknesses,
    IReadOnlyList<Guid> WeakWordIds);
