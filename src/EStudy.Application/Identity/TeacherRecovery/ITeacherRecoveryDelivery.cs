namespace EStudy.Application.Identity;

public interface ITeacherRecoveryDelivery
{
    Task SendTeacherRecoveryAsync(
        TeacherRecoveryLink link,
        CancellationToken ct
    );
}
