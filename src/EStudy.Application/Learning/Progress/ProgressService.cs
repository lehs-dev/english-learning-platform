using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Learning;

public sealed class ProgressService(
    IProgressQueries queries,
    LearnerOnboardingService onboarding
)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;
    public const int MaxPage = 1000;

    public async Task<ProgressPage<ProgressEnrollmentDto>> EnrollmentsAsync(
        Actor actor,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        var offset = Offset(page, pageSize);
        var rows = await queries.EnrollmentsAsync(
            actor.Id,
            offset,
            pageSize + 1,
            ct
        );
        return ToPage(actor, page, pageSize, rows);
    }

    public async Task<ProgressPage<ProgressLessonDto>> LessonsAsync(
        Actor actor,
        Guid enrollmentId,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        var offset = Offset(page, pageSize);
        if (enrollmentId == Guid.Empty)
            throw NotFound();
        var rows = await queries.LessonsAsync(
            actor.Id,
            enrollmentId,
            offset,
            pageSize + 1,
            ct
        );
        return ToPage(actor, page, pageSize, rows ?? throw NotFound());
    }

    public async Task<CourseProgressSummary> CourseSummaryAsync(
        Actor actor,
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        if (enrollmentId == Guid.Empty)
            throw NotFound();
        return await queries.CourseSummaryAsync(actor.Id, enrollmentId, ct)
            ?? throw NotFound();
    }

    public async Task<ProgressPage<ProgressActivityDto>> ActivityAsync(
        Actor actor,
        Guid enrollmentId,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        var offset = Offset(page, pageSize);
        if (enrollmentId == Guid.Empty)
            throw NotFound();
        var rows = await queries.ActivityAsync(
            actor.Id,
            enrollmentId,
            offset,
            pageSize + 1,
            ct
        );
        return ToPage(actor, page, pageSize, rows ?? throw NotFound());
    }

    private static int Offset(int page, int pageSize)
    {
        if (page is < 1 or > MaxPage || pageSize is < 1 or > MaxPageSize)
            throw new UseCaseException(
                400,
                "learning.invalid_progress_page",
                "Page must be 1-1000 and page size 1-50."
            );
        return (page - 1) * pageSize;
    }

    private static UseCaseException NotFound() =>
        new(404, "content.not_found", "Enrollment not found.");

    private static ProgressPage<T> ToPage<T>(
        Actor actor,
        int page,
        int pageSize,
        IReadOnlyList<T> rows
    ) =>
        new(
            actor.Id,
            page,
            pageSize,
            page < MaxPage && rows.Count > pageSize,
            rows.Take(pageSize).ToArray()
        );
}
