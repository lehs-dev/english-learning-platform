using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Application.Engagement;

public interface IStudyActivityCommit
{
    Task CommitAsync(Guid learnerId, Session session, ObservedStudyInterval? interval, DateTimeOffset observedAt, CancellationToken ct);
}

public interface IStudyPreferenceCommit
{
    Task CommitAsync(Guid learnerId, DateTimeOffset changedAt, CancellationToken ct);
}

public interface IStudyDayQueries
{
    Task<StudyDaySummary> CurrentAsync(Guid learnerId, DateTimeOffset at, CancellationToken ct);
}

public interface IStudyDayCheckIn
{
    Task<StudyDaySummary> CheckInAsync(Guid learnerId, DateOnly expectedDate, DateTimeOffset at, CancellationToken ct);
}

public sealed record StudyDaySummary(DateOnly Date, string TimeZoneId, int GoalMinutes, long ActiveSeconds,
    bool GoalReached, bool Qualified, int StreakDays, DateTimeOffset? CheckedInAt = null);
