using EStudy.Application.Identity;

namespace EStudy.Application.Learning;

public interface ITeacherGuidanceIdentity
{
    Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct);
    Task<bool> MatchesSecurityStampAsync(
        Guid userId,
        string stamp,
        CancellationToken ct
    );
    Task<bool> IsEligibleTeacherAsync(
        Guid teacherId,
        string permission,
        CancellationToken ct
    );
    Task<long> ReadAuthorizationEpochAsync(Guid userId, CancellationToken ct);
}
