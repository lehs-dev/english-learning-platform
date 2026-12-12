using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public interface IStudyCompletionRewards
{
    Task<int> GrantAsync(
        Guid learnerId,
        SelfStudySession session,
        DateTimeOffset now,
        CancellationToken ct
    );
}
