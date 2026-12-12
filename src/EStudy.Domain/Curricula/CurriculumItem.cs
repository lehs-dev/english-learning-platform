using EStudy.Domain.Common;

namespace EStudy.Domain.Curricula;

public sealed class CurriculumItem
{
    private CurriculumItem() { }

    internal CurriculumItem(
        Guid id,
        Guid curriculumVersionId,
        Guid chapterId,
        Guid logicalId,
        int position,
        CurriculumResource resource
    )
    {
        Id = id;
        CurriculumVersionId = curriculumVersionId;
        ChapterId = chapterId;
        LogicalId = logicalId;
        Position = position;
        Kind = resource.Kind;
        CourseVersionId = resource.CourseVersionId;
        LessonId = resource.LessonId;
        VocabularyCollectionId = resource.VocabularyCollectionId;
        VocabularyGroupId = resource.VocabularyGroupId;
    }

    public Guid Id { get; private set; }
    public Guid CurriculumVersionId { get; private set; }
    public Guid ChapterId { get; private set; }
    public Guid LogicalId { get; private set; }
    public int Position { get; private set; }
    public CurriculumResourceKind Kind { get; private set; }
    public Guid? CourseVersionId { get; private set; }
    public Guid? LessonId { get; private set; }
    public Guid? VocabularyCollectionId { get; private set; }
    public Guid? VocabularyGroupId { get; private set; }
    public CurriculumResource Resource =>
        Kind switch
        {
            CurriculumResourceKind.SentenceLesson =>
                CurriculumResource.SentenceLesson(
                    CourseVersionId!.Value,
                    LessonId!.Value
                ),
            CurriculumResourceKind.GrammarLesson =>
                CurriculumResource.GrammarLesson(
                    CourseVersionId!.Value,
                    LessonId!.Value
                ),
            CurriculumResourceKind.VocabularyGroup =>
                CurriculumResource.VocabularyGroup(
                    VocabularyCollectionId!.Value,
                    VocabularyGroupId!.Value
                ),
            _ => throw new DomainException(
                "curriculum.invalid_resource",
                "The resource kind is not supported."
            ),
        };
}
