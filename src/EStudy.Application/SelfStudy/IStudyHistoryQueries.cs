namespace EStudy.Application.SelfStudy;

public interface IStudyHistoryQueries
{
    Task<object> HistoryAsync(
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
    Task<object> HistoryDetailAsync(
        Guid learner,
        Guid id,
        CancellationToken ct
    );
}
