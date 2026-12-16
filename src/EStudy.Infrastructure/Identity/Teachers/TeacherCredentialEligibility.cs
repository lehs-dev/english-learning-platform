using EStudy.Application.Identity.Access;
using EStudy.Infrastructure.Identity.Access;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace EStudy.Infrastructure.Identity;

// Bridges Identity callback objects to the shared application eligibility service.
internal static class TeacherCredentialEligibility
{
    internal static Task<bool> IsEligibleAsync(
        StudyDbContext db,
        IdentityUser<Guid> user,
        AccountState state,
        CancellationToken ct
    ) =>
        new TeacherCredentialAccess(
            new SqlIdentityAccountFacts(db)
        ).IsEligibleAsync(
            IdentityCredentialProjection.From(user),
            IdentityCredentialProjection.From(state)!,
            ct
        );
}
