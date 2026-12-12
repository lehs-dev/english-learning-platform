namespace EStudy.Application.Engagement;

public sealed record StudyDayCheckInView(
    Guid AccountId,
    StudyDaySummary StudyDay
);
