using EStudy.Application.Identity;

namespace EStudy.Core.Tests.Shared;

internal sealed class TestIdentity(Actor actor) : IIdentityAccess
{
    internal Actor Current { get; set; } = actor;

    public Task<bool> LoginAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task LogoutAsync(CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult<Actor?>(Current.Id == userId ? Current : null);
}
