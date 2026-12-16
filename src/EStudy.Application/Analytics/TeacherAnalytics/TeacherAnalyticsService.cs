using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Analytics;

public sealed class TeacherAnalyticsService(
    ITeacherAnalyticsStore store,
    ITeacherSessionIdentity session,
    IAuthorizationContext authorization,
    ITeacherAnalyticsUnitOfWork unitOfWork,
    AccountGovernanceAuthority authority,
    IIdentityAccess identity,
    TimeProvider clock
)
{
    private const int PageSize = 50;

    public Task<TeacherAnalyticsPage> VersionsAsync(
        int page,
        CancellationToken ct
    )
    {
        if (page is < 1 or > 10000)
            throw new UseCaseException(
                400,
                "analytics.invalid_page",
                "Invalid page."
            );
        return VersionsCoreAsync(page, ct);
    }

    public async Task<TeacherAnalyticsRelease> ReadAsync(
        Guid versionId,
        int year,
        int month,
        CancellationToken ct
    )
    {
        await using var transaction = await authorization.BeginAsync(ct);
        var teacherId = await RequireTeacherAsync(ct);
        var courseId = await store.FindScopedCourseAsync(
            teacherId,
            versionId,
            ct
        ) ?? throw Missing();
        await unitOfWork.AcquirePublicationAsync(
            courseId,
            PublicationLock.Shared,
            ct
        );
        if (!await store.IsScopedVersionAsync(teacherId, versionId, ct))
            throw Missing();
        var slice = RequireSlice(versionId, year, month);
        var seal = await store.ReadSealAsync(slice, ct);
        await transaction.CommitAsync(ct);
        return View(slice, seal);
    }

    public Task<TeacherAnalyticsRelease> SealAsync(
        SealAnalyticsInput input,
        CancellationToken ct
    )
    {
        var reason = input.Reason?.Trim();
        if (
            input.ExpectedAccountId == Guid.Empty
            || input.CourseVersionId == Guid.Empty
            || reason is not { Length: > 0 and <= 500 }
        )
            throw new UseCaseException(
                400,
                "analytics.invalid_seal",
                "Account, version and a reason are required."
            );
        return SealCoreAsync(input with { Reason = reason }, ct);
    }

    private async Task<TeacherAnalyticsPage> VersionsCoreAsync(
        int page,
        CancellationToken ct
    )
    {
        await using var transaction = await authorization.BeginAsync(ct);
        var teacherId = await RequireTeacherAsync(ct);
        var versions = await store.ReadVersionsAsync(
            teacherId,
            (page - 1) * PageSize,
            PageSize + 1,
            ct
        );
        await transaction.CommitAsync(ct);
        return new(
            versions.Take(PageSize).ToArray(),
            page,
            versions.Count > PageSize
        );
    }

    private async Task<TeacherAnalyticsRelease> SealCoreAsync(
        SealAnalyticsInput input,
        CancellationToken ct
    )
    {
        // Sealing is an explicit command with structural administrator authority,
        // both global scopes and a recent step-up. Reads never create a seal.
        await using var transaction = await authorization.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ReadTeacherAnalytics,
            true,
            true,
            ct
        );
        if (
            !actor.Scopes.Contains(UserManagementScope.AllLearners)
            || !actor.Scopes.Contains(UserManagementScope.AllTeachers)
        )
            throw AccountGovernanceAuthority.Denied();
        if (actor.UserId != input.ExpectedAccountId)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Refresh current account."
            );

        var courseId = await store.FindPublishedCourseAsync(
            input.CourseVersionId,
            ct
        ) ?? throw Missing();
        await unitOfWork.AcquirePublicationAsync(
            courseId,
            PublicationLock.Exclusive,
            ct
        );
        if (!await store.IsPublishedVersionAsync(input.CourseVersionId, ct))
            throw Missing();
        var slice = RequireSlice(
            input.CourseVersionId,
            input.Year,
            input.Month
        );
        var existing = await store.ReadSealAsync(slice, ct);
        if (existing is not null)
        {
            await transaction.CommitAsync(ct);
            return View(slice, existing);
        }

        var counts = await store.ReadCountsAsync(slice, ct);
        var rates = AnalyticsContract.Project(slice, counts).Metrics;
        var now = clock.GetUtcNow();
        var seal = new TeacherAnalyticsSeal(
            input.CourseVersionId,
            slice.PeriodStartUtc,
            now,
            actor.UserId,
            rates?.Completion.RatePercent,
            rates?.Error.RatePercent
        );
        store.AddSeal(seal);
        unitOfWork.AddAudit(
            new(
                actor.UserId,
                "analytics.teacher.seal",
                "CourseVersion",
                input.CourseVersionId,
                now,
                Guid.NewGuid(),
                new { slice.PeriodStartUtc, input.Reason }
            )
        );
        await unitOfWork.SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return View(slice, seal);
    }

    private async Task<Guid> RequireTeacherAsync(CancellationToken ct)
    {
        var ticket = await session.ReadSessionAsync(ct)
            ?? throw AccountGovernanceAuthority.Denied();
        var actor = await identity.GetActorAsync(ticket.UserId, ct)
            ?? throw AccountGovernanceAuthority.Denied();
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || actor.AccountKind != "Teacher"
            || actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.ReadTeacherAnalytics)
            || !await session.HasCurrentSecurityStampAsync(
                actor.Id,
                ticket.Stamp,
                ct
            )
            || !await session.IsEligibleTeacherAsync(
                actor.Id,
                Permissions.ReadTeacherAnalytics,
                ct
            )
        )
            throw AccountGovernanceAuthority.Denied();
        return actor.Id;
    }

    private AnalyticsSlice RequireSlice(Guid versionId, int year, int month) =>
        AnalyticsSlice.TryCreate(versionId, year, month, clock.GetUtcNow())
        ?? throw new UseCaseException(
            400,
            "analytics.invalid_month",
            "Choose one of the last 12 closed UTC months."
        );

    private static TeacherAnalyticsRelease View(
        AnalyticsSlice slice,
        TeacherAnalyticsSeal? seal
    ) =>
        new(
            slice.CourseVersionId,
            slice.PeriodStartUtc,
            slice.PeriodEndUtc,
            seal?.CompletionRatePercent,
            seal?.ErrorRatePercent
        );

    private static UseCaseException Missing() =>
        new(
            404,
            "analytics.version_unavailable",
            "Course version unavailable."
        );
}
