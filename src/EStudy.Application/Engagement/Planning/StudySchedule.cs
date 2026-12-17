using EStudy.Domain.Engagement.Planning;

namespace EStudy.Application.Engagement.Planning;

public sealed record StudySchedule(
    LearningDay Day,
    StudyPlan? Plan,
    StudyPlan? UpcomingPlan,
    IReadOnlyList<StudyTask> Tasks,
    int Awarded,
    int Streak
);
