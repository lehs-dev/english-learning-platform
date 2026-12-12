using EStudy.Domain.Common;

namespace EStudy.Domain.Curricula;

public sealed record CurriculumResource
{
    private CurriculumResource(
        CurriculumResourceKind kind,
        Guid? courseVersionId,
        Guid? lessonId,
        Guid? vocabularyCollectionId,
        Guid? vocabularyGroupId
    )
    {
        Kind = kind;
        CourseVersionId = courseVersionId;
        LessonId = lessonId;
        VocabularyCollectionId = vocabularyCollectionId;
        VocabularyGroupId = vocabularyGroupId;
    }

    public CurriculumResourceKind Kind { get; }
    public Guid? CourseVersionId { get; }
    public Guid? LessonId { get; }
    public Guid? VocabularyCollectionId { get; }
    public Guid? VocabularyGroupId { get; }

    public static CurriculumResource SentenceLesson(
        Guid courseVersionId,
        Guid lessonId
    ) =>
        Lesson(
            CurriculumResourceKind.SentenceLesson,
            courseVersionId,
            lessonId
        );

    public static CurriculumResource GrammarLesson(
        Guid courseVersionId,
        Guid lessonId
    ) =>
        Lesson(CurriculumResourceKind.GrammarLesson, courseVersionId, lessonId);

    public static CurriculumResource VocabularyGroup(
        Guid collectionId,
        Guid groupId
    )
    {
        RequireIdentifiers(collectionId, groupId);
        return new(
            CurriculumResourceKind.VocabularyGroup,
            null,
            null,
            collectionId,
            groupId
        );
    }

    private static CurriculumResource Lesson(
        CurriculumResourceKind kind,
        Guid courseVersionId,
        Guid lessonId
    )
    {
        RequireIdentifiers(courseVersionId, lessonId);
        return new(kind, courseVersionId, lessonId, null, null);
    }

    private static void RequireIdentifiers(Guid parentId, Guid resourceId)
    {
        if (parentId == Guid.Empty || resourceId == Guid.Empty)
            throw new DomainException(
                "curriculum.invalid_resource",
                "Each resource needs its physical ID and parent ID."
            );
    }
}
