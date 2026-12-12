namespace EStudy.Application.Engagement;

public sealed record StudyDayCheckInInput(
    Guid ExpectedAccountId,
    DateOnly ExpectedDate
);
