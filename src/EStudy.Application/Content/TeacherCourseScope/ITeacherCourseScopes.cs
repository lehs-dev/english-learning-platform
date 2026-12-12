namespace EStudy.Application.Content;

public interface ITeacherCourseScopes
{
    Task<TeacherCourseScopeView?> ReadAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    );
    Task<TeacherCourseScopeView> ChangeAsync(
        TeacherCourseScopeInput input,
        CancellationToken ct
    );
    Task<IReadOnlyList<TeacherCourseChoice>> GuidanceCoursesAsync(
        CancellationToken ct
    );
}
