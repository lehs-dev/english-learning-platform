using EStudy.Domain.Catalog;
using EStudy.Domain.Common;
using EStudy.Domain.Identity.Profiles;

namespace EStudy.Domain.Engagement.Planning;

public sealed class StudyPlan
{
    private StudyPlan() { }

    public long Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public long PathId { get; private set; }
    public byte StartLevel { get; private set; }
    public byte GoalLevel { get; private set; }
    public short DailyMinutes { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public string State { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static StudyPlan Start(
        LearnerProfile profile,
        LearningPathVersion path,
        DateOnly startsOn,
        DateTime utc
    )
    {
        if (
            path.State != "Live"
            || path.Id <= 0
            || utc.Kind != DateTimeKind.Utc
        )
            throw new DomainException(
                "planning.path_unavailable",
                "Choose a published path."
            );
        return new StudyPlan
        {
            LearnerId = profile.UserId,
            PathId = path.Id,
            // The plan stores the first CEFR band. A beginner has no attained level.
            StartLevel = profile.CurrentLevel ?? 1,
            GoalLevel = profile.TargetLevel
                ?? throw new DomainException(
                    "planning.empty",
                    "Choose a target."
                ),
            DailyMinutes = profile.MinutesPerDay,
            StartsOn = startsOn,
            CreatedAt = utc,
            State = "Active",
        };
    }

    public IReadOnlyList<StudyTask> Schedule(
        IReadOnlyList<PlannedLesson> lessons
    )
    {
        if (Id <= 0 || State != "Active" || lessons.Count == 0)
            throw new DomainException(
                "planning.empty",
                "A saved active plan needs available lessons."
            );
        var tasks = new List<StudyTask>();
        var day = StartsOn;
        var used = 0;
        short position = 0;
        var today = new HashSet<long>();
        foreach (var lesson in lessons)
        {
            var hint = StartsOn.AddDays((lesson.DayHint ?? 1) - 1);
            if (
                hint > day
                || (used > 0 && used + lesson.Minutes > DailyMinutes)
                || today.Contains(lesson.LessonId)
            )
            {
                day = hint > day ? hint : day.AddDays(1);
                used = 0;
                position = 0;
                today.Clear();
            }
            tasks.Add(StudyTask.Schedule(this, lesson, day, ++position));
            today.Add(lesson.LessonId);
            used += lesson.Minutes;
        }
        return tasks;
    }

    public void Replace(
        IEnumerable<StudyTask> future,
        DateOnly today,
        DateTime utc
    )
    {
        if (
            State != "Active"
            || utc < CreatedAt
            || utc.Kind != DateTimeKind.Utc
        )
            throw new DomainException(
                "planning.invalid_plan",
                "Cannot replace this plan."
            );
        var pending = future.Where(t => t.CompletedAttemptId == null).ToArray();
        if (
            pending.Any(t =>
                t.PlanId != Id || t.StudyDate <= today || t.CancelledAt != null
            )
        )
            throw new DomainException(
                "planning.invalid_cancellation",
                "Only pending future tasks can be cancelled."
            );
        foreach (var task in pending)
            task.Cancel(utc);
        State = "Replaced";
    }

    public void Finish(bool hasUnfinishedTasks)
    {
        if (State != "Active" || hasUnfinishedTasks)
            throw new DomainException(
                "planning.incomplete",
                "The active plan still has outstanding tasks."
            );
        State = "Finished";
    }
}
