using EStudy.Application.Identity.Access;
using Microsoft.AspNetCore.Identity;

namespace EStudy.Infrastructure.Identity.Access;

internal sealed class LoadedIdentityUsers
{
    private readonly Dictionary<Guid, IdentityUser<Guid>> users = [];

    internal IdentityCredentialSnapshot? Remember(IdentityUser<Guid>? user)
    {
        if (user is null)
            return null;
        users[user.Id] = user;
        return IdentityCredentialProjection.From(user);
    }

    internal IdentityUser<Guid> Require(Guid userId) =>
        users.GetValueOrDefault(userId)
        ?? throw new InvalidOperationException(
            "Load the identity before performing a credential operation."
        );
}
