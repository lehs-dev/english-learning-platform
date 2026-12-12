namespace EStudy.Application.Identity;

public interface ITeacherPartnershipStore
{
    Task<TeacherDecisionReceiptView> DecideAsync(
        Guid applicationId,
        TeacherDecisionInput input,
        bool approve,
        CancellationToken ct
    );
    Task<TeacherPartnershipView> ReadAsync(CancellationToken ct);
    Task<TeacherActivationView> ActivateAsync(
        TeacherActivationInput input,
        string password,
        CancellationToken ct
    );
    Task<TeacherGrantView> ReissueAsync(
        Guid teacherId,
        TeacherReissueInput input,
        CancellationToken ct
    );
    Task<TeacherWorkspaceView> WorkspaceAsync(CancellationToken ct);
    Task<bool> LoginAsync(
        string username,
        string password,
        CancellationToken ct
    );
}
