using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement.Planning;

public sealed class LearningDay
{
    private LearningDay() { }

    public Guid LearnerId { get; private set; }
    public DateOnly StudyDate { get; private set; }
    public string TimeZoneId { get; private set; } = null!;
    public DateTime StartUtc { get; private set; }
    public DateTime EndUtc { get; private set; }
    public DateTime? CheckedInAt { get; private set; }

    public static LearningDay Pin(
        Guid learner,
        DateTime utc,
        TimeZoneInfo zone,
        LearningDay? previous
    )
    {
        if (
            learner == Guid.Empty
            || utc.Kind != DateTimeKind.Utc
            || (
                previous != null
                && (previous.LearnerId != learner || previous.EndUtc > utc)
            )
        )
            throw new DomainException(
                "planning.invalid_window",
                "The previous day and current time must be consecutive and belong to this learner."
            );
        var (date, start, end) = StudyDayWindow.Bounds(
            utc,
            zone,
            previous?.StudyDate,
            previous?.EndUtc
        );
        return new LearningDay
        {
            LearnerId = learner,
            StudyDate = date,
            TimeZoneId = zone.Id,
            StartUtc = start.UtcDateTime,
            EndUtc = end.UtcDateTime,
        };
    }

    public bool Contains(DateTime utc) =>
        utc.Kind == DateTimeKind.Utc && utc >= StartUtc && utc < EndUtc;

    public void CheckIn(DateTime utc)
    {
        if (!Contains(utc))
            throw new DomainException(
                "planning.outside_day",
                "Check in during this study day."
            );
        CheckedInAt ??= utc;
    }
}
