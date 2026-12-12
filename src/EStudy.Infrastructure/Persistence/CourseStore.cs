using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Domain.Media;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseStore(StudyDbContext db, CourseVersionAccessStore access, DemoMediaPolicy mediaPolicy)
    : ICourseRepository, ICourseQueries, IUnitOfWork, ICourseReviewAuditWriter
{
    public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) => db.CourseVersions.Include(c => c.Lessons).Include(c => c.Sections).ThenInclude(s => s.Lessons).ThenInclude(l => l.Blocks).ThenInclude(b => b.Exercise).Include(c => c.Lessons).ThenInclude(l => l.Blocks).ThenInclude(b => b.Video).Include(c => c.Topics).Include(c => c.ReviewRequests).Include(c => c.Contributors).SingleOrDefaultAsync(c => c.Id == id, ct);
    public Task<bool> CanAuthorAsync(CourseVersion version, Actor actor, CancellationToken ct) =>
        version.AuthorId == actor.Id ? Task.FromResult(true) : actor.AccountKind != "Teacher" || actor.Has(Permissions.AdminAccess) ? Task.FromResult(false) :
        db.CourseVersions.AnyAsync(v => v.Id == version.Id && TeacherAccessQuery.EligibleTeachers(db, Permissions.ManageOwnTeacherProfile).Contains(actor.Id) &&
            db.Set<TeacherCourseScope>().Any(scope => scope.TeacherId == actor.Id && scope.CourseId == v.CourseId && scope.Authoring) &&
            !db.CourseVersions.Any(other => other.CourseId == v.CourseId && (other.AuthorId != v.AuthorId || !other.ContributorProvenanceComplete)), ct);
    public Task<Guid?> FindLinkedAccountAsync(Guid userId, CancellationToken ct) =>
        db.Set<TeacherAccountLink>().AsNoTracking()
            .Where(x => x.LearnerId == userId || x.TeacherId == userId)
            .Select(x => (Guid?)(x.LearnerId == userId ? x.TeacherId : x.LearnerId)).SingleOrDefaultAsync(ct);

    public async Task RequireReadyMediaAsync(CourseVersion version, CancellationToken ct)
    {
        var blocks = version.Lessons.SelectMany(lesson => lesson.Blocks);
        var bindings = blocks.Where(block => block.Video is not null)
            .SelectMany(block => new[]
            {
                ((Guid?)block.Video!.VideoAssetId, block.IsAudio ? "audio" : "video"),
                (block.Video.CaptionsAssetId, "text/vtt"), (block.Video.TranscriptAssetId, "text/plain")
            }).Concat(blocks.Where(block => block.Exercise?.EvaluatorVersion == QuizExercise.Version)
                .SelectMany(block => QuizExercise.Read(block.Payload, block.Exercise!.AnswerJson).Prompt.Questions)
                .Select(question => (question.AudioAssetId, "audio"))).Distinct();
        foreach (var (id, mimeType) in bindings)
        {
            if (id is not Guid assetId)
                continue;
            var asset = await db.Set<MediaAsset>().AsNoTracking().SingleOrDefaultAsync(row => row.Id == assetId, ct);
            if (asset is { Status: MediaStatus.Ready } && DemoMediaPolicy.Matches(asset.MimeType, mimeType) && mediaPolicy.IsApproved(asset))
            {
                var payload = await db.Set<PrivateMediaPayload>().AsNoTracking().SingleOrDefaultAsync(row => row.AssetId == assetId, ct);
                if (payload?.ReadVerified(asset) is not null)
                    continue;
            }
            throw new UseCaseException(409, "media.course_resource_unavailable", "Media, phụ đề hoặc bản chép lời của khóa chưa sẵn sàng.");
        }
    }
    public Task<int?> FindLatestOwnedVersionNumberAsync(Guid courseId, Guid authorId, CancellationToken ct) =>
        db.CourseVersions.Where(version => version.CourseId == courseId).GroupBy(version => version.CourseId)
            .Where(versions => versions.All(version => version.AuthorId == authorId))
            .Select(versions => (int?)versions.Max(version => version.Number)).SingleOrDefaultAsync(ct);
    public void Add(CourseVersion version)
    {
        // Topics are predefined seed rows: attach them as unchanged so EF only
        // inserts the VersionTopics join rows, never duplicate Topic rows.
        foreach (var topic in version.Topics)
            db.Attach(topic);
        db.CourseVersions.Add(version);
    }
    void ICourseReviewAuditWriter.Add(CourseReviewAudit audit) => db.Set<GovernanceAuditLog>().Add(new GovernanceAuditLog(audit));
    public async Task CommitAsync(CancellationToken ct)
    {
        try
        {
            await access.SaveLearningChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // A failed save leaves its entities tracked as Added/Modified;
            // a retry in the same request (e.g. recording the loser's key
            // after a session race) would re-insert them and fail again.
            // Discard the failed changes so the next save only writes new
            // ones; the request scope ends here on every other path.
            var profileConflict = ex is DbUpdateConcurrencyException &&
                ex.Entries.Any(e => e.Entity is EStudy.Domain.Learning.LearningProfile);
            var sessionConflict = ex is DbUpdateConcurrencyException &&
                ex.Entries.Any(e => e.Entity is EStudy.Domain.Learning.Session);
            db.ChangeTracker.Clear();
            if (sessionConflict || IsUniqueViolation(ex, "PK_SessionCompletions")
                || IsUniqueViolation(ex, "UX_SessionActivities_AcknowledgmentKey")
                || IsUniqueViolation(ex, "PK_SessionAssistance") || IsUniqueViolation(ex, "UX_SessionAssistance_RequestKey"))
                throw new UseCaseException(409, "learning.session_concurrent_update", "Refresh the session and retry.");
            if (profileConflict || IsUniqueViolation(ex, "PK_LearningProfiles"))
                throw new UseCaseException(409, "profile.concurrent_update", "Reload profile before saving.");
            if (ex is DbUpdateConcurrencyException)
                throw new UseCaseException(409, "content.concurrent_update", "Refresh the course and retry.");
            if (IsUniqueViolation(ex, "IX_ReviewRequests_CourseVersionId") || IsUniqueViolation(ex, "IX_ReviewRequests_CourseVersionId_Round")
                || IsUniqueViolation(ex, "IX_CourseVersions_CourseId_Number"))
                throw new UseCaseException(409, "content.concurrent_update", "Refresh the course and retry.");
            if (IsEnrollmentConflict(ex))
                throw new UseCaseException(409, "learning.enrollment_exists", "Already enrolled.");
            if (IsOpenSessionConflict(ex))
                throw new UseCaseException(409, "learning.session_exists", "A session is already open for this lesson.");
            if (IsUniqueViolation(ex, "UX_AnswerSubmissions_Session_Key") || IsUniqueViolation(ex, "UX_AnswerSubmissions_Session_Exercise_Attempt"))
                throw new UseCaseException(409, "learning.answer_concurrent_update", "An answer was accepted concurrently.");
            if (IsRequestKeyConflict(ex))
                throw new UseCaseException(409, "learning.request_key_conflict", "The same request key was used concurrently.");
            throw;
        }
    }
    public async Task CommitReorderAsync(Guid courseId, CancellationToken ct)
    {
        // Stage every row in a disjoint positive range (the CHECK constraints
        // forbid negative positions). EF must restore even unchanged positions.
        await using var tx = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        if (tx is null)
            await GovernanceSecurityTransaction.RequireHeldAsync(db, ct);
        try
        {
            var course = db.ChangeTracker.Entries<CourseVersion>().Single(e => e.Entity.Id == courseId);
            var revision = course.Property(c => c.Revision).OriginalValue;
            // Acquire the root write lock and check the original revision before
            // touching children. A concurrent reorder must not stage stale rows.
            var matched = await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE content.CourseVersions SET Revision = Revision WHERE Id = {courseId} AND Revision = {revision}", ct);
            if (matched != 1)
                throw new UseCaseException(409, "content.concurrent_update", "Refresh the course and retry.");

            var sections = db.ChangeTracker.Entries<Section>()
                .Where(e => e.Property<Guid>("CourseVersionId").CurrentValue == courseId)
                .Select(e => e.Property(s => s.Position)).ToArray();
            var lessons = db.ChangeTracker.Entries<Lesson>()
                .Where(e => e.Property<Guid>("CourseVersionId").CurrentValue == courseId)
                .Select(e => e.Property(l => l.Position)).ToArray();
            var lessonIds = course.Entity.Lessons.Select(lesson => lesson.Id).ToHashSet();
            var blocks = db.ChangeTracker.Entries<ContentBlock>().Where(entry => lessonIds.Contains(entry.Entity.LessonId))
                .Select(entry => entry.Property(block => block.Position)).ToArray();
            if (blocks.All(position => !position.IsModified))
                blocks = [];
            var originalMax = sections.Select(p => p.OriginalValue)
                .Concat(lessons.Select(p => p.OriginalValue)).Concat(blocks.Select(p => p.OriginalValue))
                .DefaultIfEmpty(0).Max();
            var targetMax = sections.Select(p => p.CurrentValue)
                .Concat(lessons.Select(p => p.CurrentValue)).Concat(blocks.Select(p => p.CurrentValue))
                .DefaultIfEmpty(0).Max();
            var offset = Math.Max(originalMax, targetMax);
            if (originalMax > int.MaxValue - offset)
                throw new UseCaseException(409, "content.reorder_recovery_required", "Existing content positions require recovery before reordering.");

            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE content.Sections SET [Position] = [Position] + {offset} WHERE [CourseVersionId] = {courseId}", ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE content.Lessons SET [Position] = [Position] + {offset} WHERE [CourseVersionId] = {courseId}", ct);
            if (blocks.Length > 0)
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE block SET [Position] = block.[Position] + {offset}
                    FROM content.ContentBlocks block JOIN content.Lessons lesson ON lesson.Id = block.LessonId
                    WHERE lesson.CourseVersionId = {courseId}
                    """, ct);
            // Raw SQL bypassed EF's snapshots. Align the original positions
            // with the staged database values so EF's unique-index dependency
            // graph does not see a circular swap of the old positions.
            ShiftPositions(sections, offset);
            ShiftPositions(lessons, offset);
            ShiftPositions(blocks, offset);
            await db.SaveChangesAsync(ct);
            if (tx is not null)
                await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new UseCaseException(409, "content.concurrent_update", "Refresh the course and retry.");
        }
    }

    private static void ShiftPositions<TEntity>(
        IEnumerable<Microsoft.EntityFrameworkCore.ChangeTracking.PropertyEntry<TEntity, int>> positions, int offset) where TEntity : class
    {
        foreach (var position in positions)
        {
            position.OriginalValue = checked(position.OriginalValue + offset);
            position.IsModified = true;
        }
    }

    // SQL Server reports a duplicate unique-index row as 2601 and a
    // unique-constraint violation as 2627. Only the enrollments
    // (UserId, CourseVersionId) index maps to an idempotent retry; every
    // other unique violation keeps its original failure.
    private static bool IsEnrollmentConflict(DbUpdateException ex) =>
        IsUniqueViolation(ex, "IX_Enrollments_UserId_CourseVersionId");

    // Same pattern for a concurrent session start: the filtered unique
    // index on open sessions (EnrollmentId, LessonId) means the winner's
    // session is the one to return.
    private static bool IsOpenSessionConflict(DbUpdateException ex) =>
        IsUniqueViolation(ex, "IX_Sessions_EnrollmentId_LessonId");

    // A duplicate request key, whether it hits the Sessions row or the
    // recorded-request table, means a concurrent request with the same
    // key committed first; the use case re-reads that answer.
    private static bool IsRequestKeyConflict(DbUpdateException ex) =>
        IsUniqueViolation(ex, "IX_Sessions_EnrollmentId_StartRequestKey")
        || IsUniqueViolation(ex, "IX_SessionStartRequests_EnrollmentId_RequestKey");

    private static bool IsUniqueViolation(DbUpdateException ex, string indexName) =>
        ex.InnerException is SqlException sql
        && (sql.Number == 2601 || sql.Number == 2627)
        && sql.Message.Contains(indexName, StringComparison.Ordinal);
    public async Task<CatalogPage> CatalogAsync(CatalogFilter filter, CancellationToken ct)
    {
        const int pageSize = 30;
        var query = ActivePublications();
        if (filter.Level.HasValue)
            query = query.Where(c => c.Level == filter.Level.Value);
        // SQL Server default collation is case-insensitive; Contains maps to
        // a parameterized LIKE, so search text cannot inject a pattern.
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(c => c.Title.Contains(filter.Search!));
        // Filter the version's own topics (not other versions of its course).
        // Any translates to EXISTS, preserving one row per version.
        if (filter.TopicSlug is { } slug)
            query = query.Where(c => c.Topics.Any(t => t.Slug == slug));
        if (filter.SkillSlug is { } skill)
            query = query.Where(c => c.Topics.Any(t => t.Slug == skill));
        if (filter.TeacherId is Guid teacher)
            query = query.Where(c => c.AuthorId == teacher);
        if (filter.Paid is bool paid)
            query = query.Where(c => (c.PriceVnd > 0) == paid);
        if (filter.ExcludeEnrolledBy is Guid learner)
        {
            var ownedCourses = from enrollment in db.Enrollments
                               join version in db.CourseVersions on enrollment.CourseVersionId equals version.Id
                               where enrollment.UserId == learner && enrollment.Status != EnrollmentStatus.Withdrawn
                               select version.CourseId;
            query = query.Where(course => !ownedCourses.Contains(course.CourseId));
        }
        var total = await query.CountAsync(ct);
        var totalPages = (total + pageSize - 1) / pageSize;
        var page = Math.Clamp(filter.Page, 1, 1000);
        var rows = await query.OrderByDescending(c => c.PublishedAt).ThenBy(c => c.Id).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.CourseId,
                c.Title,
                c.Level,
                c.PublishedAt,
                c.PriceVnd,
                TeacherName = db.AccountStates.Where(a => a.UserId == c.AuthorId && !a.IsSuspended)
                    .Select(a => a.DisplayName).FirstOrDefault()
            }).ToListAsync(ct);
        return new CatalogPage(rows.Select(c => new CatalogItem(c.Id, c.Title, c.Level.ToString(), c.PublishedAt,
            c.PriceVnd, c.TeacherName, c.CourseId)).ToArray(), total, page, pageSize, totalPages);
    }
    public async Task<CoursePreview?> PreviewAsync(Guid id, string? topicSlug, CancellationToken ct)
    {
        var query = ActivePublications().Where(c => c.Id == id);
        if (topicSlug is not null)
            query = query.Where(c => c.Topics.Any(t => t.Slug == topicSlug));
        return await ReadPreviewAsync(query, ct);
    }

    internal Task<CoursePreview?> PinnedOutlineAsync(Guid id, CancellationToken ct) =>
        ReadPreviewAsync(ReadableVersions().Where(version => version.Id == id), ct);

    private async Task<CoursePreview?> ReadPreviewAsync(IQueryable<CourseVersion> query, CancellationToken ct)
    {
        var course = await query.Include(c => c.Sections).ThenInclude(s => s.Lessons).Include(c => c.Topics).SingleOrDefaultAsync(ct);
        if (course is null)
            return null;
        var teacherName = await db.AccountStates.Where(a => a.UserId == course.AuthorId && !a.IsSuspended)
            .Select(a => a.DisplayName).SingleOrDefaultAsync(ct);
        var lessons = course.Sections.OrderBy(section => section.Position)
            .SelectMany(section => section.Lessons.OrderBy(lesson => lesson.Position)).ToArray();
        var lessonIds = lessons.Select(lesson => lesson.Id).ToArray();
        var quizzes = await db.ContentBlocks.AsNoTracking()
            .Where(block => lessonIds.Contains(block.LessonId) && block.Type == BlockType.Exercise &&
                block.SchemaVersion == QuizExercise.Version && block.Exercise != null && block.Exercise.EvaluatorVersion == QuizExercise.Version)
            .GroupBy(block => block.LessonId)
            .Select(group => new { LessonId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.LessonId, row => row.Count, ct);
        var media = await ReadOutlineMediaAsync(lessonIds, ct);
        var previewLessons = lessons.Select(lesson => new PreviewLessonDto(lesson.Id, lesson.Title, lesson.Position,
            quizzes.GetValueOrDefault(lesson.Id), media[lesson.Id].Count(kind => kind == "video"),
            media[lesson.Id].Count(kind => kind == "audio"))).ToArray();
        return new CoursePreview(course.Id, course.CourseId, course.Title, course.Level.ToString(), course.PublishedAt,
            previewLessons,
            course.PriceVnd, course.Summary, course.Objective, teacherName is null ? null : course.AuthorId, teacherName,
            course.Topics.OrderBy(t => t.Slug).Select(t => new TopicDto(t.Slug, t.Name)).ToArray());
    }

    private async Task<ILookup<Guid, string>> ReadOutlineMediaAsync(Guid[] lessonIds, CancellationToken ct)
    {
        var media = await (from block in db.ContentBlocks.AsNoTracking()
                           join attachment in db.Set<VideoAttachment>() on block.Id equals attachment.BlockId
                           join asset in db.Set<MediaAsset>() on attachment.VideoAssetId equals asset.Id
                           where lessonIds.Contains(block.LessonId) && block.Type == BlockType.Instruction &&
                                 asset.Status == MediaStatus.Ready &&
                                 db.Set<PrivateMediaPayload>().Any(payload => payload.AssetId == asset.Id)
                           select new { block.LessonId, block.Payload, Asset = asset }).ToArrayAsync(ct);
        // Count only direct lesson attachments, using the same payload kind and rights as playback.
        return media.Where(row => ContentBlock.HasVideoPayload(row.Payload) && mediaPolicy.IsApproved(row.Asset))
            .Select(row => new
            {
                row.LessonId,
                row.Asset.MimeType,
                Kind = ContentBlock.IsAudioPayload(row.Payload) ? "audio" : "video"
            })
            .Where(row => DemoMediaPolicy.Matches(row.MimeType, row.Kind))
            .ToLookup(row => row.LessonId, row => row.Kind);
    }

    private IQueryable<CourseVersion> ReadableVersions() =>
        db.CourseVersions.AsNoTracking().Where(version => version.Status == PublicationStatus.Published
            && !db.Set<CourseVersionAccessBlock>().Any(block => block.CourseVersionId == version.Id));

    private IQueryable<CourseVersion> ActivePublications() =>
        ReadableVersions().Where(version =>
            db.Set<PublicationWindow>().Any(window => window.CourseVersionId == version.Id && window.EndedAt == null));

    public async Task<IReadOnlyList<CourseDto>> OwnAsync(Guid authorId, CancellationToken ct)
    {
        var rows = await ReadAsync(db.CourseVersions.Where(c => c.AuthorId == authorId ||
            (TeacherAccessQuery.EligibleTeachers(db, Permissions.ManageOwnTeacherProfile).Contains(authorId) &&
             db.Set<TeacherCourseScope>().Any(scope => scope.TeacherId == authorId && scope.CourseId == c.CourseId && scope.Authoring) &&
             !db.CourseVersions.Any(other => other.CourseId == c.CourseId && (other.AuthorId != c.AuthorId || !other.ContributorProvenanceComplete)))), ct);
        var publishedIds = rows.Where(version => version.Status is "Published" or "Archived").Select(version => version.Id).ToArray();
        if (publishedIds.Length == 0)
            return rows;
        var publications = await db.CourseVersions.AsNoTracking().Where(version => publishedIds.Contains(version.Id))
            .Select(version => new
            {
                version.Id,
                version.AuthorId,
                Active = db.Set<PublicationWindow>().Any(window => window.CourseVersionId == version.Id && window.EndedAt == null),
                Blocked = db.Set<CourseVersionAccessBlock>().Any(block => block.CourseVersionId == version.Id),
            }).ToDictionaryAsync(version => version.Id, ct);
        return rows.Select(row =>
        {
            if (!publications.TryGetValue(row.Id, out var publication))
                return row;
            return row with
            {
                PublicationState = publication.Blocked ? "Hidden" :
                    row.Status == "Published" && !publication.Active ? "Superseded" : row.Status,
                CanArchive = row.Status == "Published" && publication.AuthorId == authorId && publication.Active && !publication.Blocked,
            };
        }).ToArray();
    }
    public Task<IReadOnlyList<CourseDto>> PendingAsync(CancellationToken ct) => ReadAsync(db.CourseVersions.Where(c => c.Status == PublicationStatus.InReview || c.Status == PublicationStatus.Approved), ct);
    private static async Task<IReadOnlyList<CourseDto>> ReadAsync(IQueryable<CourseVersion> source, CancellationToken ct)
    {
        var rows = await source.AsNoTracking().OrderBy(c => c.Title).ThenBy(c => c.Id).Take(50).Include(c => c.Lessons).Include(c => c.Sections).ThenInclude(s => s.Lessons).ThenInclude(l => l.Blocks).ThenInclude(b => b.Exercise).Include(c => c.Topics).ToListAsync(ct);
        return rows.Select(CourseUseCases.ToDto).ToArray();
    }
}
