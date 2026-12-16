using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

public sealed class TeacherProfileAccess(
    ITeacherProfileIdentity context,
    AccountGovernanceAuthority authority,
    IIdentityAccess identity,
    TimeProvider clock
)
{
    internal async Task<Guid> RequireReviewerAsync(
        bool stepUp,
        CancellationToken ct
    )
    {
        if (context.LocalDemoEnabled)
        {
            var ticket = await context.ReadSessionAsync()
                ?? throw AccountGovernanceAuthority.Denied();
            var active = await context.IsCurrentSessionAsync(
                ticket.UserId,
                ticket.Stamp,
                clock.GetUtcNow(),
                ct
            );
            var reviewer =
                active && ticket.ExpiresAt > clock.GetUtcNow()
                    ? await identity.GetActorAsync(ticket.UserId, ct)
                    : null;
            if (
                reviewer?.AccountKind != "Admin"
                || !reviewer.Has(Permissions.AdminAccess)
                || !reviewer.Has(Permissions.Review)
                || !reviewer.Has(Permissions.TeacherApplicationReview)
            )
                throw AccountGovernanceAuthority.Denied();
            return reviewer.Id;
        }
        var actor = await authority.RequireAsync(
            Permissions.TeacherProfileReview,
            false,
            stepUp,
            ct
        );
        if (!actor.Scopes.Contains(UserManagementScope.AllTeachers))
            throw AccountGovernanceAuthority.Denied();
        return actor.UserId;
    }

    internal async Task<Guid> RequireTeacherAsync(CancellationToken ct)
    {
        var ticket = await context.ReadSessionAsync()
            ?? throw AccountGovernanceAuthority.Denied();
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || !await context.IsEligibleTeacherAsync(ticket.UserId, ct)
            || !await context.IsCurrentSessionAsync(
                ticket.UserId,
                ticket.Stamp,
                clock.GetUtcNow(),
                ct
            )
        )
            throw AccountGovernanceAuthority.Denied();
        return ticket.UserId;
    }
}
