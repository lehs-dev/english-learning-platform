using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public interface ILessonCompletionUnitOfWork
{
    Task CommitAsync(
        Guid learnerId,
        Session completed,
        ObservedStudyInterval? interval,
        CancellationToken ct
    );
    Task<IReadOnlyList<CompletionXpDto>> ReadXpAsync(
        Guid learnerId,
        Guid sessionId,
        CancellationToken ct
    ) => Task.FromResult<IReadOnlyList<CompletionXpDto>>([]);
}
