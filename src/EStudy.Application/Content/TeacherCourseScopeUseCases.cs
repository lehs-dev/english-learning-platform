using EStudy.Application.Common;

namespace EStudy.Application.Content;

public sealed class TeacherCourseScopeUseCases(ITeacherCourseScopes store)
{
    public Task<TeacherCourseScopeView?> ReadAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    ) => store.ReadAsync(teacherId, versionId, ct);

    public Task<IReadOnlyList<TeacherCourseChoice>> GuidanceCoursesAsync(
        CancellationToken ct
    ) => store.GuidanceCoursesAsync(ct);

    public Task<TeacherCourseScopeView> ChangeAsync(
        TeacherCourseScopeInput input,
        CancellationToken ct
    )
    {
        if (
            input.ExpectedAccountId == Guid.Empty
            || input.TeacherId == Guid.Empty
            || input.AnchorVersionId == Guid.Empty
            || input.ExpectedRevision == Guid.Empty
            || input.Reason?.Trim().Length is not (>= 1 and <= 500)
            || input.ExpectedRevision is null
                && !(input.Authoring || input.Guidance || input.Analytics)
        )
            throw new UseCaseException(
                400,
                "teachers.invalid_assignment",
                "Valid identifiers, revision and reason required."
            );
        return store.ChangeAsync(
            input with
            {
                Reason = input.Reason!.Trim(),
            },
            ct
        );
    }
}
