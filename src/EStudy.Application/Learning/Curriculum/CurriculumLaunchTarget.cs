namespace EStudy.Application.Learning;

public sealed record CurriculumLaunchTarget(
    string Kind,
    Guid? CourseVersionId,
    Guid? LessonId,
    string? VocabularyCollectionSlug,
    Guid? VocabularyGroupId,
    Guid? EnrollmentId = null
);
