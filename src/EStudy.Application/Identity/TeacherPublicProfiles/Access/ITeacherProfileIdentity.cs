using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

public interface ITeacherProfileIdentity
{
    bool LocalDemoEnabled { get; }
    Task<MfaSessionIdentity?> ReadSessionAsync();
    Task<bool> IsEligibleTeacherAsync(Guid teacherId, CancellationToken ct);
    Task<bool> IsCurrentSessionAsync(
        Guid userId,
        string stamp,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<long> ReadAuthorizationEpochAsync(Guid userId, CancellationToken ct);
}
