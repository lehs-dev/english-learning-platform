using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

public sealed class StudyDay
{
    private readonly List<StudyDayInterval> _intervals = [];

    private StudyDay() { }

    public StudyDay(Guid id, Guid learnerId, StudyDayWindow window)
    {
        if (id == Guid.Empty || learnerId == Guid.Empty)
            throw new DomainException("engagement.invalid_identity", "Study day and Learner identities are required.");
        Id = id;
        LearnerId = learnerId;
        Date = window.Date;
        TimeZoneId = window.TimeZoneId;
        GoalMinutes = window.GoalMinutes;
        StartUtc = window.StartUtc;
        EndUtc = window.EndUtc;
    }

    public Guid Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public DateOnly Date { get; private set; }
    public string TimeZoneId { get; private set; } = null!;
    public int GoalMinutes { get; private set; }
    public DateTimeOffset StartUtc { get; private set; }
    public DateTimeOffset EndUtc { get; private set; }
    public long ActiveTicks { get; private set; }
    public DateTimeOffset? GoalReachedAt { get; private set; }
    public DateTimeOffset? CheckedInAt { get; private set; }
    public DateTimeOffset? QualifiedAt { get; private set; }
    public Guid? QualifyingSessionId { get; private set; }
    public Guid? QualifyingReviewLogId { get; private set; }
    public IReadOnlyCollection<StudyDayInterval> Intervals => _intervals.AsReadOnly();
    public StudyDayWindow Window => new(Date, TimeZoneId, GoalMinutes, StartUtc, EndUtc);

    // Explicit check-in is a separate fact: never qualifies the day, adds time or grants XP.
    public void CheckIn(DateTimeOffset at)
    {
        if (!Window.Contains(at))
            throw new DomainException("engagement.invalid_check_in", "Check-in must be within the pinned study day.");
        CheckedInAt ??= at.ToUniversalTime();
    }

    public bool Observe(Guid intervalId, ObservedStudyInterval interval, DateTimeOffset at)
    {
        var start = interval.StartUtc > StartUtc ? interval.StartUtc : StartUtc;
        var end = interval.EndUtc < EndUtc ? interval.EndUtc : EndUtc;
        if (start >= end)
            return false;

        // Existing spans are disjoint. Keep one row for the resulting union and
        // remove the others, so repeated and overlapping observations add no time.
        var overlaps = _intervals.Where(span => span.StartUtc <= end && span.EndUtc >= start).ToArray();
        long covered = 0;
        StudyDayInterval? union = null;
        foreach (var span in overlaps)
        {
            if (span.StartUtc < start)
                start = span.StartUtc;
            if (span.EndUtc > end)
                end = span.EndUtc;
            covered += (span.EndUtc - span.StartUtc).Ticks;
            if (union is null)
                union = span;
            else
                _intervals.Remove(span);
        }
        if (union is null)
            _intervals.Add(new StudyDayInterval(intervalId, Id, start, end));
        else
            union.Extend(start, end);

        ActiveTicks += (end - start).Ticks - covered;
        if (GoalReachedAt is not null || ActiveTicks < TimeSpan.FromMinutes(GoalMinutes).Ticks)
            return false;
        GoalReachedAt = at.ToUniversalTime();
        return true;
    }

    public void QualifyFromCompletion(Guid sessionId, DateTimeOffset at) => Qualify(sessionId, null, at);

    public void QualifyFromDueReview(Guid reviewLogId, DateTimeOffset at) => Qualify(null, reviewLogId, at);

    private void Qualify(Guid? sessionId, Guid? reviewLogId, DateTimeOffset at)
    {
        if (sessionId == Guid.Empty || reviewLogId == Guid.Empty || !Window.Contains(at))
            throw new DomainException("engagement.invalid_qualification", "A committed fact inside the study day is required.");
        if (QualifiedAt is not null)
            return;
        QualifiedAt = at.ToUniversalTime();
        QualifyingSessionId = sessionId;
        QualifyingReviewLogId = reviewLogId;
    }
}

public sealed class StudyDayInterval
{
    private StudyDayInterval() { }

    internal StudyDayInterval(Guid id, Guid studyDayId, DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        if (id == Guid.Empty)
            throw new DomainException("engagement.invalid_identity", "Study interval identity is required.");
        Id = id;
        StudyDayId = studyDayId;
        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public Guid Id { get; private set; }
    public Guid StudyDayId { get; private set; }
    public DateTimeOffset StartUtc { get; private set; }
    public DateTimeOffset EndUtc { get; private set; }

    internal void Extend(DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        StartUtc = startUtc;
        EndUtc = endUtc;
    }
}
