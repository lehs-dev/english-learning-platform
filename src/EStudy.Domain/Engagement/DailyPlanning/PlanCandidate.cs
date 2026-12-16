namespace EStudy.Domain.Engagement;

public sealed record PlanCandidate(
    PlanTaskKind Kind,
    string Scope,
    string Title,
    int? Seconds,
    Guid TargetId,
    Guid? CourseVersionId = null,
    Guid? LessonId = null,
    Guid? EnrollmentId = null,
    Guid? CycleRevision = null,
    Guid? CurriculumVersionId = null,
    Guid? ChapterId = null,
    Guid? CurriculumItemId = null
);
