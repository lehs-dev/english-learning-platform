using EStudy.Domain.Identity.Profiles;

namespace EStudy.Application.Identity.Profiles;

public interface IManagementQueries
{
    Task<List<AccountProfile>> AccountsAsync(CancellationToken ct);
    Task<List<AuditEvent>> AuditAsync(CancellationToken ct);
    Task<List<TeacherProfile>> TeachersAsync(CancellationToken ct);
    Task<LearningTotals> MetricsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    );
    Task<List<WorkGroup>> GroupsAsync(CancellationToken ct);
    Task<long[]> MembershipsAsync(Guid id, CancellationToken ct);
    Task<string[]> CodesAsync(CancellationToken ct);
    Task<long> SaveGroupAsync(
        long? id,
        string name,
        string[] permissions,
        byte[]? expected,
        CancellationToken ct
    );
    Task AssignAsync(Guid id, long[] groups, CancellationToken ct);
    Task<long[]> CredentialsAsync(Guid id, CancellationToken ct);
    Task BindAsync(Guid id, long[] assets, CancellationToken ct);
}
