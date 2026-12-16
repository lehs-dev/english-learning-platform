using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

// No learner identifiers, counts or mutable data. A suppressed row is also
// permanently sealed so later changes cannot reveal cohort membership.
public sealed class TeacherAnalyticsSeal
{
    private TeacherAnalyticsSeal() { }

    public TeacherAnalyticsSeal(
        Guid versionId,
        DateTimeOffset month,
        DateTimeOffset sealedAt,
        Guid sealedBy,
        decimal? completionRate,
        decimal? errorRate
    )
    {
        if (
            versionId == Guid.Empty
            || sealedBy == Guid.Empty
            || month.Offset != TimeSpan.Zero
            || month.Day != 1
            || month.TimeOfDay != TimeSpan.Zero
            || sealedAt < month.AddMonths(1)
            || completionRate.HasValue != errorRate.HasValue
            || completionRate is < 0 or > 100
            || errorRate is < 0 or > 100
            || completionRate is decimal c && decimal.Round(c, 2) != c
            || errorRate is decimal e && decimal.Round(e, 2) != e
        )
            throw new DomainException(
                "analytics.invalid_seal",
                "Invalid closed cohort release."
            );
        CourseVersionId = versionId;
        PeriodStartUtc = month;
        SealedAt = sealedAt.ToUniversalTime();
        SealedBy = sealedBy;
        CompletionRatePercent = completionRate;
        ErrorRatePercent = errorRate;
    }

    public Guid CourseVersionId { get; private set; }
    public DateTimeOffset PeriodStartUtc { get; private set; }
    public DateTimeOffset SealedAt { get; private set; }
    public Guid SealedBy { get; private set; }
    public decimal? CompletionRatePercent { get; private set; }
    public decimal? ErrorRatePercent { get; private set; }
}
