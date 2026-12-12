namespace EStudy.Application.Identity.Administration;

public interface IAccountGovernance
{
    Task SuspendAsync(
        Guid admin,
        Guid id,
        ChangeAccountSuspensionRequest input,
        CancellationToken ct
    );
    Task SetTeacherRoleAsync(
        Guid admin,
        Guid id,
        ChangeCourseCreationPermissionRequest input,
        CancellationToken ct
    );
}
