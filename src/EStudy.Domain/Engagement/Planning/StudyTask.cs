using EStudy.Domain.Common;
using EStudy.Domain.Learning.Attempts;

namespace EStudy.Domain.Engagement.Planning;

public sealed class StudyTask
{
    private StudyTask() { }

    public long Id { get; private set; }
    public long PlanId { get; private set; }
    public Guid LearnerId { get; private set; }
    public long PathId { get; private set; }
    public long GroupId { get; private set; }
    public long LessonId { get; private set; }
    public DateOnly StudyDate { get; private set; }
    public short SortNo { get; private set; }
    public short BudgetMinutes { get; private set; }
    public long? CompletedAttemptId { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    internal static StudyTask Schedule(
        StudyPlan plan,
        PlannedLesson lesson,
        DateOnly day,
        short sortNo
    )
    {
        if (
            lesson.PathId != plan.PathId
            || lesson.GroupId <= 0
            || lesson.LessonId <= 0
            || lesson.Minutes <= 0
            || lesson.DayHint is <= 0
            || day < plan.StartsOn
            || sortNo <= 0
        )
            throw new DomainException(
                "planning.invalid_task",
                "Invalid lesson, path, position or duration."
            );
        return new StudyTask
        {
            PlanId = plan.Id,
            LearnerId = plan.LearnerId,
            PathId = plan.PathId,
            GroupId = lesson.GroupId,
            LessonId = lesson.LessonId,
            StudyDate = day,
            SortNo = sortNo,
            BudgetMinutes = lesson.Minutes,
        };
    }

    internal void Cancel(DateTime utc) => CancelledAt = utc;

    public void Complete(LearningDay day, LearningAttempt attempt)
    {
        if (
            CancelledAt != null
            || CompletedAttemptId != null
            || day.LearnerId != LearnerId
            || (
                attempt.StudyTaskId is long target
                    ? target != Id
                    : day.StudyDate != StudyDate
            )
            || attempt.LearnerId != LearnerId
            || attempt.LessonId != LessonId
            || !attempt.IsSelfStudy
            || attempt.Id <= 0
            || attempt.RetryOfId != null
            || attempt.State != "Completed"
            || attempt.EndedAt is not { } end
            || !day.Contains(end)
        )
            throw new DomainException(
                "planning.invalid_completion",
                "Complete the selected self-study task with a matching original attempt."
            );
        CompletedAttemptId = attempt.Id;
    }
}
