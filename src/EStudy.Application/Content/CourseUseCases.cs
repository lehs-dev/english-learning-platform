using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Common;

namespace EStudy.Application.Content;

public sealed record ExerciseDto(Guid Id, string Type, string EvaluatorVersion, JsonElement Answer, string? Feedback, bool Required, int MaxPoints, string? Hint = null);
public sealed record ContentBlockDto(Guid Id, string Type, int Position, string SchemaVersion, JsonElement Payload,
    ExerciseDto? Exercise, bool RequiresAcknowledgment = false);
public sealed record LessonDto(Guid Id, Guid SectionId, string Title, int Position, IReadOnlyList<ContentBlockDto> Blocks, decimal? PassThresholdOverride = null);
public sealed record SectionDto(Guid Id, string Title, string? Objective, int Position, bool IsDefault, IReadOnlyList<LessonDto> Lessons);
public sealed record TopicDto(string Slug, string Name);
public sealed record CourseDto(Guid Id, Guid CourseId, string Title, string Level, string Status, Guid Revision, string? ReviewNote, IReadOnlyList<LessonDto> Lessons, string? Summary = null, string? Objective = null, IReadOnlyList<TopicDto>? Topics = null, IReadOnlyList<SectionDto>? Sections = null, int VersionNumber = 1, Guid? BasedOnVersionId = null, decimal? PassThresholdOverride = null, int PriceVnd = 0, bool CanArchive = false)
{
    public string? PublicationState { get; init; }
}
public sealed record CatalogItem(Guid Id, string Title, string Level, DateTimeOffset? PublishedAt, int PriceVnd = 0,
    string? TeacherName = null, Guid? CourseId = null);
public sealed record CatalogFilter(ProficiencyLevel? Level, string? Search, int Page, string? TopicSlug = null,
    Guid? TeacherId = null, bool? Paid = null, string? SkillSlug = null, Guid? ExcludeEnrolledBy = null);
public sealed record CatalogPage(IReadOnlyList<CatalogItem> Items, int Total, int Page, int PageSize, int TotalPages);
public sealed record PreviewLessonDto(Guid Id, string Title, int Position,
    int QuizCount = 0, int VideoCount = 0, int AudioCount = 0);
public sealed record CoursePreview(Guid Id, Guid CourseId, string Title, string Level, DateTimeOffset? PublishedAt,
    IReadOnlyList<PreviewLessonDto> Lessons, int PriceVnd = 0, string? Summary = null, string? Objective = null,
    Guid? TeacherId = null, string? TeacherName = null, IReadOnlyList<TopicDto>? Topics = null)
{
    public const int DefaultLessonMinutes = 5;
    public int LessonCount => Lessons.Count;
    public int QuizCount => Lessons.Sum(lesson => lesson.QuizCount);
    public int VideoCount => Lessons.Sum(lesson => lesson.VideoCount);
    public int AudioCount => Lessons.Sum(lesson => lesson.AudioCount);
    public int EstimatedMinutes => LessonCount * DefaultLessonMinutes;
}
public interface ICourseRepository
{
    Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> CanAuthorAsync(CourseVersion version, Actor actor, CancellationToken ct) => Task.FromResult(version.AuthorId == actor.Id);
    Task RequireReadyMediaAsync(CourseVersion version, CancellationToken ct) => Task.CompletedTask;
    Task<int?> FindLatestOwnedVersionNumberAsync(Guid courseId, Guid authorId, CancellationToken ct);
    void Add(CourseVersion version);
    Task<Guid?> FindLinkedAccountAsync(Guid userId, CancellationToken ct);
}
public interface ICourseQueries
{
    Task<CatalogPage> CatalogAsync(CatalogFilter filter, CancellationToken ct);
    Task<CoursePreview?> PreviewAsync(Guid id, string? topicSlug, CancellationToken ct);
    Task<IReadOnlyList<CourseDto>> OwnAsync(Guid authorId, CancellationToken ct);
    Task<IReadOnlyList<CourseDto>> PendingAsync(CancellationToken ct);
}
public sealed class CourseUseCases(ICourseRepository repository, ICourseQueries queries, IUnitOfWork unitOfWork,
    TimeProvider clock, ICourseReviewAuditWriter reviewAudit, ICoursePublications publications, IPrivilegedContentTransaction security)
{
    public async Task<CatalogPage> CatalogAsync(string? level, string? search, int page, CancellationToken ct, string? topic = null,
        Guid? teacher = null, bool? paid = null, string? skill = null, Guid? excludeEnrolledBy = null)
    {
        ProficiencyLevel? parsedLevel = null;
        if (!string.IsNullOrWhiteSpace(level))
        {
            if (!TryParseLevel(level, out var parsed))
                throw new UseCaseException(400, "content.invalid_level", "Choose A1–C2.");
            parsedLevel = parsed;
        }
        var query = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (query is { Length: > 160 })
            throw new UseCaseException(400, "content.invalid_search", "Search must contain 1 to 160 characters.");
        return await queries.CatalogAsync(new CatalogFilter(parsedLevel, query, Math.Clamp(page, 1, 1000),
            NormalizeTopicSlug(topic), teacher, paid, NormalizeTopicSlug(skill), excludeEnrolledBy), ct);
    }

    private static string? NormalizeTopicSlug(string? topic)
    {
        if (string.IsNullOrWhiteSpace(topic))
            return null;
        if (Topic.TryFromSlug(topic, out var resolved))
            return resolved.Slug;
        throw new UseCaseException(400, "content.invalid_topic", "Choose a topic from the predefined list.");
    }
    // Level must be exactly one of the six CEFR codes (case-insensitive).
    // Enum.TryParse alone also accepts numbers ("0" -> A1) and, for
    // comma-joined names, values outside the contract, so the name list
    // is checked first.
    public static bool TryParseLevel(string? level, out ProficiencyLevel parsed)
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(level))
            return false;
        var trimmed = level.Trim();
        if (!Enum.GetNames<ProficiencyLevel>().Contains(trimmed, StringComparer.OrdinalIgnoreCase))
            return false;
        return Enum.TryParse(trimmed, true, out parsed);
    }
    // UC-04 preview returns titles and counts for published content.
    // Unpublished/missing ids return 404 so
    // the existence of unpublished content is not leaked.
    public async Task<CoursePreview> PreviewAsync(Guid id, CancellationToken ct, string? topic = null)
    {
        if (id == Guid.Empty)
            throw new UseCaseException(404, "content.not_found", "Course not found.");
        return await queries.PreviewAsync(id, NormalizeTopicSlug(topic), ct)
            ?? throw new UseCaseException(404, "content.not_found", "Course not found.");
    }
    public Task<IReadOnlyList<CourseDto>> OwnAsync(Actor actor, CancellationToken ct)
    {
        Require(actor, Permissions.Create);
        return queries.OwnAsync(actor.Id, ct);
    }
    public Task<IReadOnlyList<CourseDto>> PendingAsync(Actor actor, CancellationToken ct)
    {
        RequireAdmin(actor, Permissions.Review);
        return queries.PendingAsync(ct);
    }
    public Task<CourseDto> CreateAsync(Actor actor, string title, string level, CancellationToken ct,
        string? summary = null, string? objective = null, IReadOnlyList<string>? topicSlugs = null, int priceVnd = 0) =>
        security.ExecuteAsync(actor, Permissions.Create, current => CreateCoreAsync(current, title, level, ct, summary, objective, topicSlugs, priceVnd), ct);

    private async Task<CourseDto> CreateCoreAsync(Actor actor, string title, string level, CancellationToken ct,
        string? summary, string? objective, IReadOnlyList<string>? topicSlugs, int priceVnd)
    {
        Require(actor, Permissions.Create);
        if (!TryParseLevel(level, out var parsed))
            throw new UseCaseException(400, "content.invalid_level", "Choose A1–C2.");
        var topics = ResolveTopics(topicSlugs);
        CourseVersion course;
        try
        {
            course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), actor.Id, title, parsed, Guid.NewGuid(), summary, objective, topics, priceVnd, clock.GetUtcNow());
        }
        catch (DomainException ex) { throw new UseCaseException(400, ex.Code, ex.Message); }
        repository.Add(course);
        await unitOfWork.CommitAsync(ct);
        return ToDto(course);
    }
    public Task<CourseDto> CloneAsync(Actor actor, Guid sourceId, Guid revision, CancellationToken ct) =>
        security.ExecuteAsync(actor, Permissions.Create, current => CloneCoreAsync(current, sourceId, revision, ct), ct);

    private async Task<CourseDto> CloneCoreAsync(Actor actor, Guid sourceId, Guid revision, CancellationToken ct)
    {
        Require(actor, Permissions.Create);
        var courseId = await publications.FindCourseIdAsync(sourceId, ct)
            ?? throw new UseCaseException(404, "content.not_found", "Course not found.");
        return await publications.InTransactionAsync(courseId, PublicationLock.Exclusive, async () =>
        {
            var source = await repository.FindAsync(sourceId, ct);
            if (source is null || !await repository.CanAuthorAsync(source, actor, ct))
                throw new UseCaseException(404, "content.not_found", "Course not found.");
            if (source.Revision != revision)
                throw new UseCaseException(409, "content.stale_revision", "Refresh the course and retry.");

            var latest = await repository.FindLatestOwnedVersionNumberAsync(courseId, source.AuthorId, ct)
                ?? throw new UseCaseException(409, "content.ownership_recovery_required", "The course ownership history requires review.");
            if (latest == int.MaxValue)
                throw new UseCaseException(409, "content.version_limit", "No further version numbers are available.");

            var ids = new Dictionary<Guid, Guid> { [source.Id] = Guid.NewGuid() };
            foreach (var section in source.Sections)
            {
                ids.TryAdd(section.Id, Guid.NewGuid());
                foreach (var lesson in section.Lessons)
                {
                    ids.TryAdd(lesson.Id, Guid.NewGuid());
                    foreach (var block in lesson.Blocks)
                    {
                        ids.TryAdd(block.Id, Guid.NewGuid());
                        if (block.Exercise is { } exercise)
                            ids.TryAdd(exercise.Id, Guid.NewGuid());
                    }
                }
            }

            CourseVersion draft;
            try
            {
                draft = source.CloneAsDraft(latest + 1, Guid.NewGuid(), ids, clock.GetUtcNow());
                draft.RecordContribution(actor.Id);
            }
            catch (DomainException ex) { throw new UseCaseException(409, ex.Code, ex.Message); }
            repository.Add(draft);
            await unitOfWork.CommitAsync(ct);
            return ToDto(draft);
        }, ct);
    }
    public static IReadOnlyList<Topic> ResolveTopics(IReadOnlyList<string>? topicSlugs)
    {
        if (topicSlugs is null || topicSlugs.Count == 0)
            return [];
        var normalized = topicSlugs.Select(s => s?.Trim().ToLowerInvariant()).ToArray();
        if (normalized.Any(string.IsNullOrWhiteSpace) || normalized.Distinct().Count() != normalized.Length)
            throw new UseCaseException(400, "content.invalid_topic", "Topics must be distinct.");
        if (normalized.Length > Topic.MaxPerCourse)
            throw new UseCaseException(400, "content.invalid_topic", $"Choose at most {Topic.MaxPerCourse} topics.");
        var topics = new List<Topic>();
        foreach (var slug in normalized)
        {
            if (!Topic.TryFromSlug(slug, out var topic))
                throw new UseCaseException(400, "content.invalid_topic", $"Unknown topic: {slug}. Choose from the predefined list.");
            topics.Add(topic);
        }
        return topics;
    }
    public Task<CourseDto> AddSectionAsync(Actor actor, Guid id, Guid revision, string title, string? objective, CancellationToken ct) =>
        MutateAsync(actor, id, revision, Permissions.Create, true, c => c.AddSection(Guid.NewGuid(), title, objective, Guid.NewGuid()), ct);
    public Task<CourseDto> RenameSectionAsync(Actor actor, Guid id, Guid sectionId, Guid revision, string title, string? objective, CancellationToken ct) =>
        MutateAsync(actor, id, revision, Permissions.Create, true, c => c.RenameSection(sectionId, title, objective, Guid.NewGuid()), ct);
    public Task<CourseDto> AddLessonAsync(Actor actor, Guid id, Guid revision, string title, string instruction, CancellationToken ct, Guid? sectionId = null) =>
        MutateAsync(actor, id, revision, Permissions.Create, true, c => c.AddLesson(Guid.NewGuid(), title, instruction, Guid.NewGuid(), sectionId, Guid.NewGuid(), Guid.NewGuid()), ct);
    public Task<CourseDto> EditLessonAsync(Actor actor, Guid id, Guid lessonId, Guid revision, string title, string instruction, CancellationToken ct) =>
        MutateAsync(actor, id, revision, Permissions.Create, true, c => c.EditLesson(lessonId, title, instruction, Guid.NewGuid(), Guid.NewGuid()), ct);
    // UC-20 (FR-14, BR-011): add an instruction block or an exercise to a
    // lesson. The exercise type is parsed here (unknown type -> 400); the
    // per-type schema validation lives in the Domain (ExerciseSchema) and a
    // failure leaves nothing behind. Points default to 1, required to true.
    public Task<CourseDto> AddInstructionBlockAsync(Actor actor, Guid id, Guid lessonId, Guid revision, string text,
        CancellationToken ct, bool requiresAcknowledgment = false) =>
        MutateAsync(actor, id, revision, Permissions.Create, true,
            c => c.AddInstructionBlock(lessonId, text, Guid.NewGuid(), Guid.NewGuid(), requiresAcknowledgment), ct);
    public Task<CourseDto> AddExerciseAsync(Actor actor, Guid id, Guid lessonId, Guid revision, string type,
        string promptJson, string answerJson, string? feedback, int? maxPoints, bool? required, CancellationToken ct, string? hint = null,
        bool normalizeTypingAnswer = false) =>
        MutateAsync(actor, id, revision, Permissions.Create, true, c => c.AddExercise(lessonId,
            actor.AccountKind == "Teacher"
                ? throw new UseCaseException(400, "content.use_question_bank", "Hãy tạo trắc nghiệm từ ngân hàng câu hỏi.")
                : ParseExerciseType(type),
            promptJson, answerJson, feedback, maxPoints ?? 1, required ?? true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            hint, normalizeTypingAnswer), ct);
    public Task<CourseDto> AddQuizAsync(Actor actor, Guid id, Guid lessonId, Guid revision, string prompt, string rubric,
        int questionCount, CancellationToken ct) => MutateAsync(actor, id, revision, Permissions.Create, true, course =>
            course.AddExercise(lessonId, ExerciseType.Quiz, prompt, rubric, null, questionCount, false,
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), ct);
    public Task<CourseDto> EditQuizAsync(Actor actor, Guid id, Guid lessonId, Guid blockId, Guid revision,
        string prompt, string rubric, CancellationToken ct) => MutateAsync(actor, id, revision, Permissions.Create, true,
            course => course.EditQuiz(lessonId, blockId, prompt, rubric, Guid.NewGuid()), ct);
    private static ExerciseType ParseExerciseType(string? type) => type?.Trim().ToLowerInvariant() switch
    {
        "mcq" => ExerciseType.Mcq,
        "fill-blank" => ExerciseType.FillBlank,
        "typing" => ExerciseType.Typing,
        _ => throw new UseCaseException(400, "content.invalid_exercise", "Choose mcq, fill-blank or typing.")
    };
    public Task<CourseDto> ReorderSectionsAsync(Actor actor, Guid id, Guid revision, IReadOnlyList<Guid> sectionIds, CancellationToken ct) =>
        MutateAsync(actor, id, revision, Permissions.Create, true, c =>
        {
            ValidateOrder(sectionIds, c.Sections.Select(s => s.Id).ToArray());
            c.ReorderSections(sectionIds, Guid.NewGuid());
        }, ct, reorderCommit: true);
    public Task<CourseDto> ReorderLessonsAsync(Actor actor, Guid id, Guid sectionId, Guid revision, IReadOnlyList<Guid> lessonIds, CancellationToken ct) =>
        MutateAsync(actor, id, revision, Permissions.Create, true, c =>
        {
            var section = c.Sections.FirstOrDefault(s => s.Id == sectionId)
                ?? throw new UseCaseException(404, "content.not_found", "Section not found.");
            ValidateOrder(lessonIds, section.Lessons.Select(l => l.Id).ToArray());
            c.ReorderLessons(sectionId, lessonIds, Guid.NewGuid());
        }, ct, reorderCommit: true);
    public Task<CourseDto> MoveLessonAsync(Actor actor, Guid id, Guid lessonId, Guid revision, Guid targetSectionId, int? position, CancellationToken ct) =>
        MutateAsync(actor, id, revision, Permissions.Create, true, c =>
        {
            var lesson = c.Lessons.FirstOrDefault(l => l.Id == lessonId)
                ?? throw new UseCaseException(404, "content.not_found", "Lesson not found.");
            var target = c.Sections.FirstOrDefault(s => s.Id == targetSectionId)
                ?? throw new UseCaseException(404, "content.not_found", "Section not found.");
            var source = c.Sections.First(s => s.Id == lesson.SectionId);
            var maxPosition = source == target ? target.Lessons.Count : target.Lessons.Count + 1;
            if (position.HasValue && (position.Value < 1 || position.Value > maxPosition))
                throw new UseCaseException(400, "content.invalid_position", "Position is out of range.");
            c.MoveLesson(lessonId, targetSectionId, position, Guid.NewGuid());
        }, ct, reorderCommit: true);

    public Task<CourseDto> ReorderBlocksAsync(Actor actor, Guid id, Guid lessonId, Guid revision, IReadOnlyList<Guid> blockIds, CancellationToken ct) =>
        MutateAsync(actor, id, revision, Permissions.Create, true, course =>
        {
            var lesson = course.Lessons.SingleOrDefault(lesson => lesson.Id == lessonId)
                ?? throw new UseCaseException(404, "content.not_found", "Lesson not found.");
            ValidateOrder(blockIds, lesson.Blocks.Select(block => block.Id).ToArray());
            course.ReorderBlocks(lessonId, blockIds, Guid.NewGuid());
        }, ct, reorderCommit: true);
    private static void ValidateOrder(IReadOnlyList<Guid>? ids, Guid[] existing)
    {
        if (ids is null || ids.Count != existing.Length || ids.Distinct().Count() != ids.Count || ids.Except(existing).Any())
            throw new UseCaseException(400, "content.invalid_order", "The ordered list must contain each item exactly once.");
    }
    public Task<CourseDto> SubmitAsync(Actor actor, Guid id, Guid revision, CancellationToken ct, bool requireBankExercises = false) =>
        security.ExecuteAsync(actor, Permissions.Create, current => MutateCoreAsync(current, id, revision, Permissions.Create, true,
            course =>
            {
                if (requireBankExercises && current.AccountKind == "Teacher" &&
                    course.Lessons.SelectMany(lesson => lesson.Blocks)
                        .Any(block => block.Exercise is not null && block.SchemaVersion != QuizExercise.Version))
                    throw new UseCaseException(400, "content.use_question_bank",
                        "Hãy thay bài tập cũ bằng trắc nghiệm từ ngân hàng câu hỏi trước khi gửi duyệt.");
                course.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), clock.GetUtcNow(), current.Id);
            }, ct, validateMedia: true), ct);
    public Task<CourseDto> ApproveAsync(Actor actor, Guid id, Guid revision, CancellationToken ct, Guid? requestId = null) =>
        security.ExecuteAsync(actor, Permissions.Approve, current =>
            RecordReviewAsync(current, id, revision, Permissions.Approve, CourseReviewAction.Approve,
                (course, next, now) => course.Approve(current.Id, next, now, requestId), ct), ct);

    public Task<CourseDto> ReturnAsync(Actor actor, Guid id, Guid revision, string note, CancellationToken ct, Guid? requestId = null) =>
        security.ExecuteAsync(actor, Permissions.Review, current =>
            RecordReviewAsync(current, id, revision, Permissions.Review, CourseReviewAction.Return,
                (course, next, now) => course.RequestChanges(current.Id, note, next, now, requestId), ct), ct);

    public Task<CourseDto> PublishAsync(Actor actor, Guid id, Guid revision, CancellationToken ct,
        Guid? requestId = null, Guid? expectedActiveVersionId = null) =>
        security.ExecuteAsync(actor, Permissions.Publish,
            current => PublishCoreAsync(current, id, revision, ct, requestId, expectedActiveVersionId), ct);

    public Task<CourseDto> ArchiveAsync(Actor actor, Guid id, Guid revision, CancellationToken ct) =>
        security.ExecuteAsync(actor, Permissions.Create, current => ArchiveCoreAsync(current, id, revision, ct), ct);

    private async Task<CourseDto> ArchiveCoreAsync(Actor actor, Guid id, Guid revision, CancellationToken ct)
    {
        Require(actor, Permissions.Create);
        var courseId = await publications.FindCourseIdAsync(id, ct)
            ?? throw new UseCaseException(404, "content.not_found", "Không tìm thấy khóa học.");
        return await publications.InTransactionAsync(courseId, PublicationLock.Exclusive, async () =>
        {
            var course = await repository.FindAsync(id, ct);
            if (course is null || course.AuthorId != actor.Id)
                throw new UseCaseException(404, "content.not_found", "Không tìm thấy khóa học.");
            if (course.Revision != revision)
                throw new UseCaseException(409, "content.stale_revision", "Khóa học đã thay đổi. Hãy tải lại.");
            var active = await publications.FindActiveAsync(courseId, ct);
            if (active is null || active.Window.CourseVersionId != id || active.IsBlocked)
                throw new UseCaseException(409, "content.archive_unavailable", "Chỉ lưu trữ được khóa đang công bố và có thể truy cập.");
            var now = clock.GetUtcNow();
            try
            {
                course.Archive(now, Guid.NewGuid());
                active.Window.End(now);
            }
            catch (DomainException error) { throw new UseCaseException(409, error.Code, error.Message); }
            reviewAudit.Add(new(actor.Id, CourseReviewAction.Archive, id, null, revision, course.Revision, now, active.Window.Id));
            await unitOfWork.CommitAsync(ct);
            return ToDto(course);
        }, ct);
    }

    private async Task<CourseDto> PublishCoreAsync(Actor actor, Guid id, Guid revision, CancellationToken ct,
        Guid? requestId, Guid? expectedActiveVersionId)
    {
        RequireAdmin(actor, Permissions.Publish);
        var courseId = await publications.FindCourseIdAsync(id, ct)
            ?? throw new UseCaseException(404, "content.not_found", "Course not found.");
        return await publications.InTransactionAsync(courseId, PublicationLock.Exclusive, async () =>
        {
            var course = await repository.FindAsync(id, ct)
                ?? throw new UseCaseException(404, "content.not_found", "Course not found.");
            if (course.Revision != revision)
                throw new UseCaseException(409, "content.stale_revision", "Refresh the course and retry.");

            var current = await publications.FindActiveAsync(courseId, ct);
            if (current?.Window.CourseVersionId != expectedActiveVersionId)
                throw new UseCaseException(409, "content.publication_changed", "Refresh the active publication and retry.");
            var latest = current?.VersionNumber ?? await publications.FindLatestArchivedNumberAsync(courseId, ct);
            if (latest.HasValue && course.Number <= latest.Value)
                throw new UseCaseException(409, "content.publication_order", "Supersession requires a newer course version.");

            await RequireLinkedIndependenceAsync(course, actor.Id, "content.self_publish", ct);
            if (course.ReviewerId is Guid reviewer)
                await RequireLinkedIndependenceAsync(course, reviewer, "content.self_publish", ct);
            await repository.RequireReadyMediaAsync(course, ct);
            var round = course.ApprovedReviewRequestId;
            var now = clock.GetUtcNow();
            PublicationWindow next;
            try
            {
                course.Publish(actor.Id, now, Guid.NewGuid(), requestId);
                next = PublicationWindow.Open(Guid.NewGuid(), course, actor.Id, now);
                current?.Window.End(now);
            }
            catch (DomainException ex)
            {
                throw new UseCaseException(409, ex.Code, ex.Message);
            }

            // SQL Server checks the unique active index per statement. Flush
            // the close before inserting its replacement in the same transaction.
            if (current is not null)
                await unitOfWork.CommitAsync(ct);
            publications.Add(next);
            reviewAudit.Add(new(actor.Id, CourseReviewAction.Publish, course.Id, round, revision, course.Revision, now,
                next.Id, current?.Window.Id, current?.Window.CourseVersionId));
            await unitOfWork.CommitAsync(ct);
            return ToDto(course);
        }, ct);
    }

    private Task<CourseDto> RecordReviewAsync(Actor actor, Guid id, Guid expectedRevision, string permission,
        CourseReviewAction action, Action<CourseVersion, Guid, DateTimeOffset> transition, CancellationToken ct) =>
        MutateCoreAsync(actor, id, expectedRevision, permission, false, course =>
        {
            var round = course.OpenReviewRequestId;
            var now = clock.GetUtcNow();
            transition(course, Guid.NewGuid(), now);
            reviewAudit.Add(new(actor.Id, action, course.Id, round, expectedRevision, course.Revision, now));
        }, ct, validateMedia: action == CourseReviewAction.Approve);
    private Task<CourseDto> MutateAsync(Actor actor, Guid id, Guid revision, string permission, bool ownerOnly, Action<CourseVersion> change, CancellationToken ct, bool reorderCommit = false) =>
        security.ExecuteAsync(actor, permission, current => MutateCoreAsync(current, id, revision, permission, ownerOnly, change, ct, reorderCommit), ct);

    public Task<CourseDto> ConfigureScoringAsync(Actor actor, Guid id, Guid? lessonId, Guid expectedAccountId, Guid revision, decimal? threshold, CancellationToken ct) =>
        security.ExecuteAsync(actor, Permissions.Create, current =>
        {
            if (current.Id != expectedAccountId || current.AccountKind != "Teacher" || current.Has(Permissions.AdminAccess) || !current.Has(Permissions.ConfigureScoring))
                throw new UseCaseException(403, "access.denied", "Current Teacher scoring authority is required.");
            return MutateCoreAsync(current, id, revision, Permissions.ConfigureScoring, true,
                course => course.ConfigurePassThreshold(lessonId, threshold, Guid.NewGuid()), ct);
        }, ct);

    private async Task<CourseDto> MutateCoreAsync(Actor actor, Guid id, Guid revision, string permission, bool ownerOnly, Action<CourseVersion> change,
        CancellationToken ct, bool reorderCommit = false, bool validateMedia = false)
    {
        if (ownerOnly)
            Require(actor, permission);
        else
            RequireAdmin(actor, permission);
        var course = await repository.FindAsync(id, ct);
        if (course is null || (ownerOnly && !await repository.CanAuthorAsync(course, actor, ct)))
            throw new UseCaseException(404, "content.not_found", "Course not found.");
        if (revision != course.Revision)
            throw new UseCaseException(409, "content.stale_revision", "Refresh the course and retry.");
        if (!ownerOnly)
            await RequireLinkedIndependenceAsync(course, actor.Id, "content.self_review", ct);
        if (validateMedia)
            await repository.RequireReadyMediaAsync(course, ct);
        try
        {
            change(course);
            if (ownerOnly)
                course.RecordContribution(actor.Id);
        }
        catch (DomainException ex)
        {
            // Validation failures are 400 (bad input, nothing was saved);
            // missing resources are 404; state conflicts stay 409.
            var status = ex.Code switch
            {
                "content.not_found" => 404,
                "content.reviewer_assigned" => 403,
                "content.invalid_exercise" or "content.invalid_block" or "content.invalid_threshold" => 400,
                _ => 409
            };
            throw new UseCaseException(status, ex.Code, ex.Message);
        }
        if (reorderCommit)
            await unitOfWork.CommitReorderAsync(id, ct);
        else
            await unitOfWork.CommitAsync(ct);
        return ToDto(course);
    }
    private async Task RequireLinkedIndependenceAsync(CourseVersion course, Guid actorId, string code, CancellationToken ct)
    {
        var linked = await repository.FindLinkedAccountAsync(actorId, ct);
        if (linked.HasValue && !course.IsIndependent(linked.Value))
            throw new UseCaseException(409, code, "Linked contributors cannot decide or publish this content.");
    }

    private static void Require(Actor actor, string permission)
    {
        if (!actor.Has(permission))
            throw new UseCaseException(403, "access.denied", "Permission denied.");
    }
    private static void RequireAdmin(Actor actor, string permission)
    {
        Require(actor, Permissions.AdminAccess);
        Require(actor, permission);
    }
    private static LessonDto ToLessonDto(Lesson l) => new(l.Id, l.SectionId, l.Title, l.Position,
        l.Blocks.OrderBy(b => b.Position).Select(b => new ContentBlockDto(b.Id, b.Type.ToString(), b.Position, b.SchemaVersion, Json(b.Payload),
            b.Exercise is null ? null : new ExerciseDto(b.Exercise.Id, b.SchemaVersion.Split('/')[0], b.Exercise.EvaluatorVersion,
                Json(b.Exercise.AnswerJson), b.Exercise.Feedback, b.Exercise.Required, b.Exercise.MaxPoints, b.Exercise.Hint), b.RequiresAcknowledgment)).ToArray(), l.PassThresholdOverride);
    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement.Clone();
    public static CourseDto ToDto(CourseVersion c) => new(c.Id, c.CourseId, c.Title, c.Level.ToString(),
        c.ArchivedAt.HasValue ? PublicationStatus.Archived.ToString() : c.Status.ToString(), c.Revision, c.ReviewNote,
        c.Sections.OrderBy(s => s.Position).SelectMany(s => s.Lessons.OrderBy(l => l.Position)).Select(ToLessonDto).ToArray(),
        c.Summary, c.Objective, c.Topics.OrderBy(t => t.Slug).Select(t => new TopicDto(t.Slug, t.Name)).ToArray(),
        c.Sections.OrderBy(s => s.Position).Select(s => new SectionDto(s.Id, s.Title, s.Objective, s.Position, s.IsDefault,
            s.Lessons.OrderBy(l => l.Position).Select(ToLessonDto).ToArray())).ToArray(), c.Number, c.BasedOnVersionId, c.PassThresholdOverride, c.PriceVnd);
}
