namespace EStudy.Application.Analytics.Teaching;

public sealed record TeacherReportFacts(
    Guid[] EnrolledLearners,
    IReadOnlyDictionary<Guid, int> EligibleByCourse,
    LessonCompletion[] FirstCompletions,
    IReadOnlyDictionary<Guid, (int Completed, int Passed)> Completions,
    IReadOnlyDictionary<Guid, (int Attempts, decimal? Average)> Quizzes,
    IReadOnlyDictionary<Guid, int> Unanswered
);
