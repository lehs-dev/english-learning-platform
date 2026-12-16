using EStudy.Application.Identity.Accounts;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity.TeacherPartnership;

public interface ITeacherPartnershipAccounts
{
    Task<AccountAccessSnapshot?> ReadAccessAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<AccountAccessSnapshot?> LoadForUpdateAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<TeacherAccountLink?> FindLearnerLinkAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task<TeacherAccountLink?> FindTeacherLinkAsync(
        Guid teacherId,
        CancellationToken ct
    );
    void AddPendingTeacher(PendingTeacherAccount account);
    Task<Guid> ActivateAsync(
        Guid teacherId,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<Guid> RenewActivationAsync(
        Guid teacherId,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<TeacherNoticeView[]> NoticesAsync(
        Guid learnerId,
        CancellationToken ct
    );
}
