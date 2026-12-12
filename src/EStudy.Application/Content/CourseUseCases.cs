using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using static EStudy.Application.Content.CourseAccess;

namespace EStudy.Application.Content;

public sealed class CourseUseCases(
    ICourseRepository repository,
    IStudioCourseQueries queries,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ICourseReviewAuditWriter reviewAudit,
    ICoursePublications publications,
    IPrivilegedContentTransaction security,
    ICourseOrderCommit orderCommit
)
{
    private readonly CoursePublicationWorkflow versions = new(
        repository,
        unitOfWork,
        clock,
        reviewAudit,
        publications
    );

    public Task<IReadOnlyList<CourseDto>> OwnAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        Require(actor, Permissions.Create);
        return queries.OwnAsync(actor.Id, ct);
    }

    public Task<IReadOnlyList<CourseDto>> PendingAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        RequireAdmin(actor, Permissions.Review);
        return queries.PendingAsync(ct);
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
                priceVnd,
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

    public Task<CourseDto> CloneAsync(
        Actor actor,
        Guid sourceId,
        Guid revision,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current => versions.CloneAsync(current, sourceId, revision, ct),
            ct
        );

    public Task<CourseDto> AddSectionAsync(
        Actor actor,
        Guid id,
        Guid revision,
        string title,
        string? objective,
        CancellationToken ct
    ) =>
        EditAsync(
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
        EditAsync(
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
        EditAsync(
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
        EditAsync(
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

    public Task<CourseDto> AddInstructionBlockAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        string text,
        CancellationToken ct,
        bool requiresAcknowledgment = false
    ) =>
        EditAsync(
            actor,
            id,
            revision,
            c =>
                c.AddInstructionBlock(
                    lessonId,
                    text,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    requiresAcknowledgment
                ),
            ct
        );

    public Task<CourseDto> AddExerciseAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        string type,
        string promptJson,
        string answerJson,
        string? feedback,
        int? maxPoints,
        bool? required,
        CancellationToken ct,
        string? hint = null,
        bool normalizeTypingAnswer = false
    ) =>
        EditAsync(
            actor,
            id,
            revision,
            c =>
                c.AddExercise(
                    lessonId,
                    actor.AccountKind == "Teacher"
                        ? throw new UseCaseException(
                            400,
                            "content.use_question_bank",
                            "Hãy tạo trắc nghiệm từ ngân hàng câu hỏi."
                        )
                        : CourseInput.ParseExerciseType(type),
                    promptJson,
                    answerJson,
                    feedback,
                    maxPoints ?? 1,
                    required ?? true,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    hint,
                    normalizeTypingAnswer
                ),
            ct
        );

    public Task<CourseDto> AddQuizAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        string prompt,
        string rubric,
        int questionCount,
        CancellationToken ct
    ) =>
        EditAsync(
            actor,
            id,
            revision,
            course =>
                course.AddExercise(
                    lessonId,
                    ExerciseType.Quiz,
                    prompt,
                    rubric,
                    null,
                    questionCount,
                    false,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid()
                ),
            ct
        );

    public Task<CourseDto> EditQuizAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid blockId,
        Guid revision,
        string prompt,
        string rubric,
        CancellationToken ct
    ) =>
        EditAsync(
            actor,
            id,
            revision,
            course =>
                course.EditQuiz(
                    lessonId,
                    blockId,
                    prompt,
                    rubric,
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
        EditAsync(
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
        EditAsync(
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
        EditAsync(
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

    public Task<CourseDto> ReorderBlocksAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        IReadOnlyList<Guid> blockIds,
        CancellationToken ct
    ) =>
        EditAsync(
            actor,
            id,
            revision,
            course => course.ReorderBlocks(lessonId, blockIds, Guid.NewGuid()),
            ct,
            reorderCommit: true
        );

    public Task<CourseDto> SubmitAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct,
        bool requireBankExercises = false
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current =>
                EditCoreAsync(
                    current,
                    id,
                    revision,
                    Permissions.Create,
                    course =>
                    {
                        if (
                            requireBankExercises
                            && current.AccountKind == "Teacher"
                            && course
                                .Lessons.SelectMany(lesson => lesson.Blocks)
                                .Any(block =>
                                    block.Exercise is not null
                                    && block.SchemaVersion
                                        != QuizExercise.Version
                                )
                        )
                            throw new UseCaseException(
                                400,
                                "content.use_question_bank",
                                "Hãy thay bài tập cũ bằng trắc nghiệm từ ngân hàng câu hỏi trước khi gửi duyệt."
                            );
                        course.SubmitForReview(
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            clock.GetUtcNow(),
                            current.Id
                        );
                    },
                    ct,
                    validateMedia: true
                ),
            ct
        );

    public Task<CourseDto> ApproveAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct,
        Guid? requestId = null
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Approve,
            current =>
                RecordReviewAsync(
                    current,
                    id,
                    revision,
                    Permissions.Approve,
                    CourseReviewAction.Approve,
                    (course, next, now) =>
                        course.Approve(current.Id, next, now, requestId),
                    ct
                ),
            ct
        );

    public Task<CourseDto> ReturnAsync(
        Actor actor,
        Guid id,
        Guid revision,
        string note,
        CancellationToken ct,
        Guid? requestId = null
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Review,
            current =>
                RecordReviewAsync(
                    current,
                    id,
                    revision,
                    Permissions.Review,
                    CourseReviewAction.Return,
                    (course, next, now) =>
                        course.RequestChanges(
                            current.Id,
                            note,
                            next,
                            now,
                            requestId
                        ),
                    ct
                ),
            ct
        );

    public Task<CourseDto> PublishAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct,
        Guid? requestId = null,
        Guid? expectedActiveVersionId = null
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Publish,
            current =>
                versions.PublishAsync(
                    current,
                    id,
                    revision,
                    ct,
                    requestId,
                    expectedActiveVersionId
                ),
            ct
        );

    public Task<CourseDto> ArchiveAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current => versions.ArchiveAsync(current, id, revision, ct),
            ct
        );

    public Task<CourseDto> ConfigureScoringAsync(
        Actor actor,
        Guid id,
        Guid? lessonId,
        Guid expectedAccountId,
        Guid revision,
        decimal? threshold,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current =>
            {
                if (
                    current.Id != expectedAccountId
                    || current.AccountKind != "Teacher"
                    || current.Has(Permissions.AdminAccess)
                    || !current.Has(Permissions.ConfigureScoring)
                )
                    throw new UseCaseException(
                        403,
                        "access.denied",
                        "Current Teacher scoring authority is required."
                    );
                return EditCoreAsync(
                    current,
                    id,
                    revision,
                    Permissions.ConfigureScoring,
                    course =>
                        course.ConfigurePassThreshold(
                            lessonId,
                            threshold,
                            Guid.NewGuid()
                        ),
                    ct
                );
            },
            ct
        );

    private Task<CourseDto> EditAsync(
        Actor actor,
        Guid id,
        Guid revision,
        Action<CourseVersion> change,
        CancellationToken ct,
        bool reorderCommit = false
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current =>
                EditCoreAsync(
                    current,
                    id,
                    revision,
                    Permissions.Create,
                    change,
                    ct,
                    reorderCommit
                ),
            ct
        );

    private async Task<CourseDto> EditCoreAsync(
        Actor author,
        Guid id,
        Guid revision,
        string permission,
        Action<CourseVersion> change,
        CancellationToken ct,
        bool reorderCommit = false,
        bool validateMedia = false
    )
    {
        Require(author, permission);
        var course = await ForAuthorAsync(repository, author, id, revision, ct);
        if (validateMedia)
            await repository.RequireReadyMediaAsync(course, ct);

        ApplyChange(() =>
        {
            change(course);
            course.RecordContribution(author.Id);
        });
        if (reorderCommit)
            await orderCommit.CommitReorderAsync(id, ct);
        else
            await unitOfWork.CommitAsync(ct);
        return CourseProjection.ToDto(course);
    }

    private async Task<CourseDto> RecordReviewAsync(
        Actor actor,
        Guid id,
        Guid expectedRevision,
        string permission,
        CourseReviewAction action,
        Action<CourseVersion, Guid, DateTimeOffset> transition,
        CancellationToken ct
    )
    {
        RequireAdmin(actor, permission);
        var course = await repository.FindAsync(id, ct)
            ?? throw new UseCaseException(
                404,
                "content.not_found",
                "Course not found."
            );
        RequireCurrentRevision(course, expectedRevision);
        await RequireLinkedIndependenceAsync(
            repository,
            course,
            actor.Id,
            "content.self_review",
            ct
        );
        if (action == CourseReviewAction.Approve)
            await repository.RequireReadyMediaAsync(course, ct);

        var round = course.OpenReviewRequestId;
        var now = clock.GetUtcNow();
        ApplyChange(() => transition(course, Guid.NewGuid(), now));
        reviewAudit.Add(
            new(
                actor.Id,
                action,
                course.Id,
                round,
                expectedRevision,
                course.Revision,
                now
            )
        );
        await unitOfWork.CommitAsync(ct);
        return CourseProjection.ToDto(course);
    }

    private static void ApplyChange(Action change)
    {
        try
        {
            change();
        }
        catch (DomainException ex)
        {
            var status = ex.Code switch
            {
                "content.not_found" => 404,
                "content.reviewer_assigned" => 403,
                "content.invalid_order"
                or "content.invalid_position"
                or "content.invalid_exercise"
                or "content.invalid_block"
                or "content.invalid_threshold" => 400,
                _ => 409,
            };
            throw new UseCaseException(status, ex.Code, ex.Message);
        }
    }
}
