using Lexora.Application.DTOs;

namespace Lexora.Application.Interfaces;

public interface IStatisticsService
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
    Task<DetailedAnalyticsDto> GetDetailedAnalyticsAsync(CancellationToken cancellationToken = default);
    Task<LearningIntelligenceReportDto> GetLearningIntelligenceReportAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExamScorePredictionDto>> GetExamScorePredictionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudyHistoryDayDto>> GetActivityHeatmapAsync(int days = 365, CancellationToken cancellationToken = default);
}
