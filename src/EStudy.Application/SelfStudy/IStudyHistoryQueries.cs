namespace EStudy.Application.SelfStudy;

public interface IStudyHistoryQueries
{
    Task<StudyHistoryPage> HistoryAsync(
        Guid learner,
        int page,
        int pageSize,
        bool details,
        string? module,
        string? scope,
        string? activity,
        string? mode,
        CancellationToken ct
    );
    Task<StudyHistoryDetail> HistoryDetailAsync(
        Guid learner,
        Guid id,
        CancellationToken ct
    );
}
