namespace EStudy.Application.Identity.Accounts.Provisioning;

public interface IAccountProvisioningQueries
{
    Task<AccountRoleSnapshot?> FindRoleAsync(
        string roleName,
        CancellationToken ct
    );
    Task<TeacherLearnerLinkSnapshot> ReadTeacherLearnerLinkAsync(
        Guid learnerId,
        CancellationToken ct
    );
}
