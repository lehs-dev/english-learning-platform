namespace EStudy.Application.Identity;

public static class TeacherPermissionTemplate
{
    public static IReadOnlyList<string> Grants { get; } =
        Array.AsReadOnly(
            new[]
            {
                Permissions.ManageOwnTeacherProfile,
                Permissions.ManageOwnTeacherOffering,
                Permissions.ManageOwnTeacherRelationships,
                Permissions.ReadScopedTeacherProgress,
                Permissions.ManageScopedTeacherAssignments,
            }
        );

    // Existing audit marker; changing it would invalidate template provenance.
    public const string CreationAuditAction = "teachers.role.template.tg05.v1";
}
