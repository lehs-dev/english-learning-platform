using EStudy.Domain.Common;
using EStudy.Domain.Learning;

namespace EStudy.Domain.Engagement;

// Immutable, server-observed attribution of an accepted session revision.
// Does not grant XP, qualify a day, or replace the Learner's daily union.
public sealed class SessionStudyObservation
{
    private SessionStudyObservation() { }

    public SessionStudyObservation(Session session, ObservedStudyInterval interval, DateTimeOffset observedAt)
    {
        if (session.Id == Guid.Empty || session.Revision == Guid.Empty ||
            session.Status is not (SessionStatus.Active or SessionStatus.Completed) ||
            interval.StartUtc < session.StartedAt || interval.StartUtc >= interval.EndUtc ||
            interval.EndUtc > observedAt || observedAt != session.LastActivityAt ||
            interval.EndUtc - interval.StartUtc > TimeSpan.FromSeconds(120))
            throw new DomainException("engagement.invalid_session_observation", "Invalid accepted session observation.");
        SessionId = session.Id;
        Revision = session.Revision;
        StartUtc = interval.StartUtc;
        EndUtc = interval.EndUtc;
        ObservedAt = observedAt.ToUniversalTime();
    }

    public Guid SessionId { get; private set; }
    public Guid Revision { get; private set; }
    public DateTimeOffset StartUtc { get; private set; }
    public DateTimeOffset EndUtc { get; private set; }
    public DateTimeOffset ObservedAt { get; private set; }
}

public static class ScopedStudyTime
{
    // Union only intervals already filtered to the permitted scope.
    public static long Seconds(IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> intervals)
    {
        long ticks = 0;
        DateTimeOffset? start = null, end = null;
        foreach (var interval in intervals.OrderBy(x => x.Start).ThenBy(x => x.End))
        {
            if (interval.Start >= interval.End)
                continue;
            if (end is null || interval.Start > end.Value)
            {
                if (end is not null)
                    ticks += (end.Value - start!.Value).Ticks;
                start = interval.Start;
                end = interval.End;
            }
            else if (interval.End > end.Value)
                end = interval.End;
        }
        if (end is not null)
            ticks += (end.Value - start!.Value).Ticks;
        return ticks / TimeSpan.TicksPerSecond;
    }
}
