using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Learning;

// UC-13 read contract. Only committed UC-08 facts may populate these DTOs.
public sealed record ProgressEnrollmentDto(
    Guid EnrollmentId, Guid CourseId, Guid CourseVersionId, int VersionNumber,
    string CourseTitle, int TotalLessons, int CompletedLessons, int PassedLessons,
    decimal CompletionPercent, DateTimeOffset EnrolledAt);

public sealed record ProgressLessonDto(
    Guid LessonId, string LessonTitle, int SectionPosition, int LessonPosition,
    bool IsCompleted, bool HasPassed, decimal? BestScore, Guid? LastSessionId,
    DateTimeOffset? FirstCompletedAt, Guid? OpenSessionId = null);
public sealed record CourseProgressSummary(int TotalLessons, int CompletedLessons, int PassedLessons, DateTimeOffset? FirstCompletedAt);

public sealed record ProgressActivityDto(
    Guid SessionId, Guid CourseVersionId, Guid LessonId, string LessonTitle, string Mode,
    decimal EarnedPoints, decimal MaxPoints, decimal? ScorePercent, bool? Passed,
    decimal EffectivePassThreshold, DateTimeOffset CompletedAt);

public sealed record ProgressPage<T>(Guid AccountId, int Page, int PageSize, bool HasMore, IReadOnlyList<T> Items);

// The adapter MUST filter ownership before paging, read without tracking, and
// fetch at most pageSize + 1 rows. For enrollment-scoped reads, null means
// missing OR foreign enrollment (never an empty page for a foreign enrollment).
public interface IProgressQueries
{
    Task<IReadOnlyList<ProgressEnrollmentDto>> EnrollmentsAsync(Guid userId, int offset, int take, CancellationToken ct);
    Task<CourseProgressSummary?> CourseSummaryAsync(Guid userId, Guid enrollmentId, CancellationToken ct);
    Task<IReadOnlyList<ProgressLessonDto>?> LessonsAsync(Guid userId, Guid enrollmentId, int offset, int take, CancellationToken ct);
    Task<IReadOnlyList<ProgressActivityDto>?> ActivityAsync(Guid userId, Guid enrollmentId, int offset, int take, CancellationToken ct);
}

public sealed class ProgressUseCases(IProgressQueries queries, LearnerOnboarding onboarding)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;
    public const int MaxPage = 1000;

    public async Task<ProgressPage<ProgressEnrollmentDto>> EnrollmentsAsync(Actor actor, int page, int pageSize, CancellationToken ct)
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        var offset = Offset(page, pageSize);
        var rows = await queries.EnrollmentsAsync(actor.Id, offset, pageSize + 1, ct);
        return ToPage(actor, page, pageSize, rows);
    }

    public async Task<ProgressPage<ProgressLessonDto>> LessonsAsync(Actor actor, Guid enrollmentId, int page, int pageSize, CancellationToken ct)
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        var offset = Offset(page, pageSize);
        if (enrollmentId == Guid.Empty)
            throw NotFound();
        var rows = await queries.LessonsAsync(actor.Id, enrollmentId, offset, pageSize + 1, ct);
        return ToPage(actor, page, pageSize, rows ?? throw NotFound());
    }

    public async Task<CourseProgressSummary> CourseSummaryAsync(Actor actor, Guid enrollmentId, CancellationToken ct)
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        if (enrollmentId == Guid.Empty)
            throw NotFound();
        return await queries.CourseSummaryAsync(actor.Id, enrollmentId, ct) ?? throw NotFound();
    }

    public async Task<ProgressPage<ProgressActivityDto>> ActivityAsync(Actor actor, Guid enrollmentId, int page, int pageSize, CancellationToken ct)
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        var offset = Offset(page, pageSize);
        if (enrollmentId == Guid.Empty)
            throw NotFound();
        var rows = await queries.ActivityAsync(actor.Id, enrollmentId, offset, pageSize + 1, ct);
        return ToPage(actor, page, pageSize, rows ?? throw NotFound());
    }

    private static int Offset(int page, int pageSize)
    {
        if (page is < 1 or > MaxPage || pageSize is < 1 or > MaxPageSize)
            throw new UseCaseException(400, "learning.invalid_progress_page", "Page must be 1-1000 and page size 1-50.");
        return (page - 1) * pageSize;
    }

    private static UseCaseException NotFound() => new(404, "content.not_found", "Enrollment not found.");

    private static ProgressPage<T> ToPage<T>(Actor actor, int page, int pageSize, IReadOnlyList<T> rows) =>
        new(actor.Id, page, pageSize, page < MaxPage && rows.Count > pageSize, rows.Take(pageSize).ToArray());
}
