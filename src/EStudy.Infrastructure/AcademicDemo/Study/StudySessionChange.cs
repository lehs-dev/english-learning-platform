namespace EStudy.Infrastructure.AcademicDemo;

internal readonly record struct StudySessionChange(
    bool Changed,
    StudySessionReview? Review = null
);
