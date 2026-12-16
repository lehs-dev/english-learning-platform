using EStudy.Application.Identity;
using static EStudy.Application.Learning.TeacherGuidanceErrors;

namespace EStudy.Application.Learning;

public sealed class TeacherGuidanceAccess(
    ITeacherGuidanceIdentity sessions,
    IIdentityAccess identity,
    LearnerOnboardingService onboarding,
    TimeProvider clock
)
{
    public async Task<Actor> RequireLearnerAsync(CancellationToken ct)
    {
        var actor = await CurrentAsync(ct);
        if (
            actor.AccountKind != "Learner"
            || actor.Has(Permissions.AdminAccess)
        )
            throw Denied();
        await onboarding.RequireCompletedAsync(actor, ct);
        return actor;
    }

    public async Task<Actor> RequireTeacherAsync(
        string permission,
        CancellationToken ct
    )
    {
        var actor = await CurrentAsync(ct);
        if (
            actor.AccountKind != "Teacher"
            || !actor.Has(permission)
            || !await sessions.IsEligibleTeacherAsync(actor.Id, permission, ct)
        )
            throw Denied();
        return actor;
    }

    private async Task<Actor> CurrentAsync(CancellationToken ct)
    {
        var ticket = await sessions.ReadSessionAsync(ct) ?? throw Denied();
        var actor = await identity.GetActorAsync(ticket.UserId, ct)
            ?? throw Denied();
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || !await sessions.MatchesSecurityStampAsync(
                ticket.UserId,
                ticket.Stamp,
                ct
            )
        )
            throw Denied();
        return actor;
    }
}
