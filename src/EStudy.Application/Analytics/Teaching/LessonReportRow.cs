namespace EStudy.Application.Analytics.Teaching;

public sealed record LessonReportRow(
    Guid Id,
    string Title,
    Guid VersionId,
    int Completed,
    int Passed,
    int Enrollments,
    int QuizAttempts,
    decimal? AverageQuiz,
    int Unanswered
);
