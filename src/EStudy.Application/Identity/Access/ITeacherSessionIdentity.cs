namespace EStudy.Application.Identity;

public interface ITeacherSessionIdentity
{
    Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct);
    Task<bool> HasCurrentSecurityStampAsync(
        Guid userId,
        string stamp,
        CancellationToken ct
    );
    Task<bool> IsEligibleTeacherAsync(
        Guid teacherId,
        string permission,
        CancellationToken ct
    );
}
