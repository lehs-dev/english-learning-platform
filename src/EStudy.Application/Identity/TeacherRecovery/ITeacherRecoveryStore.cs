namespace EStudy.Application.Identity;

public interface ITeacherRecoveryStore
{
    Task<TeacherRecoveryLink?> BeginAsync(
        Guid expectedAccountId,
        string email,
        string password,
        CancellationToken ct
    );
    Task ConfirmAsync(
        Guid expectedAccountId,
        string email,
        string token,
        CancellationToken ct
    );
}
