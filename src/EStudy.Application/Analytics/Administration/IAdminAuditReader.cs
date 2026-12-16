namespace EStudy.Application.Analytics.Administration;

public interface IAdminAuditReader
{
    Task<AdminAuditPage> ReadAsync(
        AdminAuditFilter filter,
        CancellationToken ct
    );
}
