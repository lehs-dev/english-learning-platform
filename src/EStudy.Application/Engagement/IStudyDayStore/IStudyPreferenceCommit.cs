namespace EStudy.Application.Engagement;

public interface IStudyPreferenceCommit
{
    Task CommitAsync(
        Guid learnerId,
        DateTimeOffset changedAt,
        CancellationToken ct
    );
}
