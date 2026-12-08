using Lexora.Domain.Common;
using Lexora.Domain.Enums;

namespace Lexora.Domain.Entities;

public class ReviewCard : Entity
{
    public Guid WordId { get; set; }
    public Word Word { get; set; } = null!;

    public LearningStatus Status { get; set; } = LearningStatus.New;
    public double EaseFactor { get; set; } = 2.5;
    public double Stability { get; set; } = 0.0;
    public double Difficulty { get; set; } = 5.0;
    public int IntervalDays { get; set; } = 0;
    public int Repetitions { get; set; } = 0;
    public int Lapses { get; set; } = 0;
    public DateTime? LastReviewedAt { get; set; }
    public DateTime NextReviewAt { get; set; } = DateTime.UtcNow;

    public int TotalReviews { get; set; } = 0;
    public int CorrectReviews { get; set; } = 0;
    public double Confidence => TotalReviews == 0 ? 0.0 : Math.Round((double)CorrectReviews / TotalReviews * 100, 1);

    // FSRS-5 native telemetry & leech guard
    public double? DesiredRetention { get; set; }
    public bool IsLeech { get; set; } = false;
    public double LastElapsedDays { get; set; } = 0.0;
    public int AverageResponseTimeMs { get; set; } = 0;

    // Closed-Loop v2.0 At-Risk tracking
    public bool IsAtRisk { get; set; } = false;
    public int ConsecutiveCleanRecalls { get; set; } = 0;

    public ICollection<StudyLog> StudyLogs { get; set; } = new List<StudyLog>();
}
