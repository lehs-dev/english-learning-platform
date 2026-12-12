namespace EStudy.Application.Identity.TeacherPartnership;

public interface ITeacherPartnershipIdentity
{
    Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct);
    Task<TeacherCredentialSnapshot?> ReadCredentialsAsync(
        Guid userId,
        CancellationToken ct
    );

    // Subsequent password operations use this exact loaded credential snapshot.
    Task<TeacherCredentialSnapshot?> LoadCredentialsAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<TeacherCredentialSnapshot?> LoadCredentialsByNameAsync(
        string userName,
        CancellationToken ct
    );
    Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<bool> HasPasswordAsync(Guid userId, CancellationToken ct);
    Task<bool> IsLockedOutAsync(Guid userId, CancellationToken ct);
    Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    );
    Task<bool> RecordFailedPasswordAsync(Guid userId, CancellationToken ct);
    Task<bool> AddPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    );
    Task<bool> PasswordSignInAsync(
        Guid userId,
        string password,
        CancellationToken ct
    );
}
