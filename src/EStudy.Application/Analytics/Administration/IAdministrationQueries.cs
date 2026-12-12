using EStudy.Application.Identity;

namespace EStudy.Application.Analytics.Administration;

public interface IAdministrationQueries
{
    Task<object> AdminDashboardAsync(Actor actor, CancellationToken ct);
    Task<object> AdminCourseRecordsAsync(
        string? q,
        string? status,
        DateOnly? start,
        DateOnly? end,
        string? sort,
        int page,
        CancellationToken ct
    );
    Task<object> AdminEnrollmentRecordsAsync(
        string? q,
        string? status,
        string? source,
        DateOnly? start,
        DateOnly? end,
        string? sort,
        int page,
        CancellationToken ct
    );
}
