using EStudy.Domain.Identity.Profiles;

namespace EStudy.Application.Identity.Profiles;

public interface IProfileStore
{
    Task<IReadOnlyList<TeacherProfile>> PendingAsync(CancellationToken ct);
    Task<bool> HasAdminAsync(CancellationToken ct);
    Task<AccountProfile?> AccountAsync(Guid id, CancellationToken ct);
    Task<LearnerProfile?> LearnerAsync(Guid id, CancellationToken ct);
    Task<TeacherProfile?> TeacherAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AuditEvent>> EventsAsync(
        string target,
        string key,
        CancellationToken ct
    );
    void Add(AccountProfile profile);
    void Add(LearnerProfile learner);
    void Add(TeacherProfile teacher);
    void Add(AuditEvent entry);
}
