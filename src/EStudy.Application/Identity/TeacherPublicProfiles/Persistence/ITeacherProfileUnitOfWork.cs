using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

public interface ITeacherProfileUnitOfWork
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    void AddAudit(
        Guid actorId,
        string action,
        TeacherPublicProfile profile,
        DateTimeOffset at
    );
    Task<bool> TrySaveAsync(CancellationToken ct);
}
