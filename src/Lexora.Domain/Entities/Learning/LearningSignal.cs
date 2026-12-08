using Lexora.Domain.Common;

namespace Lexora.Domain.Entities.Learning;

/// <summary>
/// Closed-Loop Learning error/weakness signal emitted by Practice Studio,
/// Listening Lab, or Grammar drills (v2.0 schema v3).
/// </summary>
public class LearningSignal : Entity
{
    public string SourceModule { get; set; } = string.Empty;
    public string TargetEntityType { get; set; } = string.Empty;
    public Guid TargetEntityId { get; set; }
    public int Severity { get; set; } = 1;
    public string? DetailJson { get; set; }
    public bool IsResolved { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
