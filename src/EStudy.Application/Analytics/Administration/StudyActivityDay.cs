namespace EStudy.Application.Analytics.Administration;

public sealed record StudyActivityDay(
    DateOnly Day,
    int Enrollments,
    int SelfStudyCompletions,
    int GuidedCompletions,
    int QuizAttempts,
    int DiscussionReports
);
