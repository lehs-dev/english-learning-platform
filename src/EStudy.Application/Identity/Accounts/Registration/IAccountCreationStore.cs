namespace EStudy.Application.Identity.Accounts.Registration;

public interface IAccountCreationStore
{
    Task<AccountIdentityCreationResult> CreateIdentityAsync(
        AccountIdentityCreation account,
        string password,
        CancellationToken ct
    );
    Task<bool> AssignRoleAsync(
        Guid accountId,
        string roleName,
        CancellationToken ct
    );
    void AddState(
        Guid accountId,
        string displayName,
        string accountKind,
        DateTimeOffset now,
        string? handle = null
    );
    void AddLearnerProfile(Guid accountId, string displayName);
    void AddTeacherLink(Guid learnerId, Guid teacherId, DateTimeOffset now);
}
