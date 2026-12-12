namespace EStudy.Application.Analytics.Administration;

public interface IAdministrationReports
{
    Task<object> ReadAuditAsync(
        string? action,
        Guid? targetId,
        DateOnly? day,
        int page,
        CancellationToken ct
    );
    Task<object> AnalyticsAsync(int days, CancellationToken ct);
}
