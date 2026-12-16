namespace EStudy.Application.SelfStudy;

public sealed record WeeklyStudyActivity(
    DateOnly Date,
    int Sessions,
    long DurationSeconds,
    bool CheckedIn
);
