namespace EStudy.Application.Identity.TeacherPartnership;

public interface ITeacherRoleTemplateReader
{
    Task<TeacherRoleTemplateSnapshot?> FindAsync(CancellationToken ct);
}
