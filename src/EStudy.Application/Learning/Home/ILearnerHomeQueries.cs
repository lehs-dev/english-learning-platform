namespace EStudy.Application.Learning;

public interface ILearnerHomeQueries
{
    Task<OpenLearningSessionDto?> LatestOpenSessionAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task<long> TotalXpAsync(Guid learnerId, CancellationToken ct);
}
