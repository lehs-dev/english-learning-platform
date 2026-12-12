using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Application.Engagement;

public interface IStudyActivityCommit
{
    Task CommitAsync(
        Guid learnerId,
        Session session,
        ObservedStudyInterval? interval,
        DateTimeOffset observedAt,
        CancellationToken ct
    );
}
