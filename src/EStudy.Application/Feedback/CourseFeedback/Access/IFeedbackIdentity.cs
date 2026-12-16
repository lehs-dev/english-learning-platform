using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

public interface IFeedbackIdentity
{
    Task<MfaSessionIdentity?> ReadSessionAsync();
    Task<bool> MatchesSecurityStampAsync(
        Guid userId,
        string stamp,
        CancellationToken ct
    );
    Task<bool> IsEligibleTeacherAsync(Guid userId, CancellationToken ct);
    Task<FeedbackModeratorAccount?> FindModeratorAccountAsync(
        Guid userId,
        CancellationToken ct
    );
}
