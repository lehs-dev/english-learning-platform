namespace EStudy.Application.Identity.Access;

public interface IIdentityAccountFacts
{
    Task<AccountEligibilityState?> ReadStateAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<AccountEligibilityState?> LoadStateAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<bool> HasTeacherLinkAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    );
}
