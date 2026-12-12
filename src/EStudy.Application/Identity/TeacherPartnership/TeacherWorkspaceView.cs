namespace EStudy.Application.Identity;

public sealed record TeacherWorkspaceView(
    Guid AccountId,
    string Username,
    IReadOnlySet<string> Permissions,
    bool RecoveryEmailVerified
);
