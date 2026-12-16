using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using static EStudy.Application.Content.CourseAccess;

namespace EStudy.Application.Content;

public sealed class CourseDraftService(
    ICourseRepository repository,
    IStudioCourseQueries queries,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IPrivilegedContentTransaction security,
    CourseDraftMutationService drafts,
    CourseTuitionPolicy tuition
)
{
    public Task<IReadOnlyList<CourseDto>> OwnAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        Require(actor, Permissions.Create);
        return queries.OwnAsync(actor.Id, ct);
    }

    public Task<CourseDto> CreateAsync(
        Actor actor,
        string title,
        string level,
        CancellationToken ct,
        string? summary = null,
        string? objective = null,
        IReadOnlyList<string>? topicSlugs = null,
        int priceVnd = 0
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current =>
                CreateCoreAsync(
                    current,
                    title,
                    level,
                    ct,
                    summary,
                    objective,
                    topicSlugs,
                    priceVnd
                ),
            ct
        );

    private async Task<CourseDto> CreateCoreAsync(
        Actor actor,
        string title,
        string level,
        CancellationToken ct,
        string? summary,
        string? objective,
        IReadOnlyList<string>? topicSlugs,
        int priceVnd
    )
    {
        Require(actor, Permissions.Create);
        if (!CourseInput.TryParseLevel(level, out var parsed))
            throw new UseCaseException(
                400,
                "content.invalid_level",
                "Choose A1–C2."
            );
        var topics = CourseInput.ResolveTopics(topicSlugs);
        CourseVersion course;
        try
        {
            course = CourseVersion.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                actor.Id,
                title,
                parsed,
                Guid.NewGuid(),
                summary,
                objective,
                topics,
                tuition.Price(priceVnd),
                clock.GetUtcNow()
            );
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(400, ex.Code, ex.Message);
        }
        repository.Add(course);
        await unitOfWork.CommitAsync(ct);
        return CourseProjection.ToDto(course);
    }

    public Task<CourseDto> AddSectionAsync(
        Actor actor,
        Guid id,
        Guid revision,
        string title,
        string? objective,
        CancellationToken ct
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            c => c.AddSection(Guid.NewGuid(), title, objective, Guid.NewGuid()),
            ct
        );

    public Task<CourseDto> RenameSectionAsync(
        Actor actor,
        Guid id,
        Guid sectionId,
        Guid revision,
        string title,
        string? objective,
        CancellationToken ct
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            c => c.RenameSection(sectionId, title, objective, Guid.NewGuid()),
            ct
        );

    public Task<CourseDto> AddLessonAsync(
        Actor actor,
        Guid id,
        Guid revision,
        string title,
        string instruction,
        CancellationToken ct,
        Guid? sectionId = null
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            c =>
                c.AddLesson(
                    Guid.NewGuid(),
                    title,
                    instruction,
                    Guid.NewGuid(),
                    sectionId,
                    Guid.NewGuid(),
                    Guid.NewGuid()
                ),
            ct
        );

    public Task<CourseDto> EditLessonAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        string title,
        string instruction,
        CancellationToken ct
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            c =>
                c.EditLesson(
                    lessonId,
                    title,
                    instruction,
                    Guid.NewGuid(),
                    Guid.NewGuid()
                ),
            ct
        );

    public Task<CourseDto> ReorderSectionsAsync(
        Actor actor,
        Guid id,
        Guid revision,
        IReadOnlyList<Guid> sectionIds,
        CancellationToken ct
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            course => course.ReorderSections(sectionIds, Guid.NewGuid()),
            ct,
            reorderCommit: true
        );

    public Task<CourseDto> ReorderLessonsAsync(
        Actor actor,
        Guid id,
        Guid sectionId,
        Guid revision,
        IReadOnlyList<Guid> lessonIds,
        CancellationToken ct
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            course =>
                course.ReorderLessons(sectionId, lessonIds, Guid.NewGuid()),
            ct,
            reorderCommit: true
        );

    public Task<CourseDto> MoveLessonAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        Guid targetSectionId,
        int? position,
        CancellationToken ct
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            course =>
                course.MoveLesson(
                    lessonId,
                    targetSectionId,
                    position,
                    Guid.NewGuid()
                ),
            ct,
            reorderCommit: true
        );
}
