using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

using static FeedbackRules;

public sealed class FeedbackAccess(
    IFeedbackIdentity session,
    IIdentityAccess identity,
    LearnerOnboardingService learners,
    ICourseRatingEligibility eligibility,
    IFeedbackReportQueries reports,
    IFeedbackUnitOfWork unitOfWork,
    TimeProvider clock
)
{
    internal async Task<bool> EligibleAsync(
        Guid candidate,
        ReportCase report,
        CancellationToken ct
    )
    {
        if (!await reports.IsScopedAsync(candidate, report.Id, ct))
            return false;
        var actor = await identity.GetActorAsync(candidate, ct);
        return actor is not null
            && actor.Has(Permissions.AdminAccess)
            && actor.Has(Permissions.ReadReports)
            && actor.Has(Permissions.InvestigateReports)
            && (
                actor.Has(Permissions.ResolveReports)
                || actor.Has(Permissions.DismissReports)
            )
            && await EligibleModeratorAccountAsync(candidate, ct);
    }

    internal async Task<Actor> ActorAsync(
        bool teacherAllowed,
        CancellationToken ct
    )
    {
        var ticket = await session.ReadSessionAsync()
            ?? throw AccountGovernanceAuthority.Denied();
        var actor = await identity.GetActorAsync(ticket.UserId, ct)
            ?? throw AccountGovernanceAuthority.Denied();
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || actor.Has(Permissions.AdminAccess)
            || !await session.MatchesSecurityStampAsync(
                actor.Id,
                ticket.Stamp,
                ct
            )
        )
            throw AccountGovernanceAuthority.Denied();
        if (actor.AccountKind == "Learner")
            await learners.RequireEligibleAsync(actor, ct);
        else if (
            !teacherAllowed
            || actor.AccountKind != "Teacher"
            || !await session.IsEligibleTeacherAsync(actor.Id, ct)
        )
            throw AccountGovernanceAuthority.Denied();
        return actor;
    }

    internal async Task<Guid> LockVisibleAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        var courseId = await eligibility.ResolveVisibleCourseAsync(
            versionId,
            ct
        ) ?? throw Missing();
        await unitOfWork.AcquirePublicationAsync(
            courseId,
            PublicationLock.Shared,
            ct
        );
        if (
            await eligibility.ResolveVisibleCourseAsync(versionId, ct)
            != courseId
        )
            throw Missing();
        return courseId;
    }

    private async Task<bool> EligibleModeratorAccountAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var account = await session.FindModeratorAccountAsync(userId, ct);
        return account is not null
            && account.AccountKind != "Teacher"
            && account.ActivationState == "Active"
            && !account.IsSuspended
            && account.EmailConfirmed
            && account.HasPassword
            && (
                !account.LockoutEnabled
                || account.LockoutEnd == null
                || account.LockoutEnd <= clock.GetUtcNow()
            );
    }
}
