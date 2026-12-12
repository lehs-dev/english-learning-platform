using EStudy.Application.Content;

internal static class TeacherCourseScopeEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin/teacher-course-scopes")
            .RequireAuthorization()
            .NoStore();

        admin.MapGet(
            "",
            async (
                Guid teacherId,
                Guid versionId,
                TeacherCourseScopeUseCases service,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await service.ReadAsync(teacherId, versionId, ct) is { } row
                        ? (object)row
                        : new { }
                )
        );

        admin.MapPost(
            "",
            (
                TeacherCourseScopeInput input,
                TeacherCourseScopeUseCases service,
                CancellationToken ct
            ) => service.ChangeAsync(input, ct)
        );

        api.MapGet(
                "/teacher/guidance/courses",
                (
                    HttpContext context,
                    TeacherCourseScopeUseCases service,
                    CancellationToken ct
                ) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return service.GuidanceCoursesAsync(ct);
                }
            )
            .RequireAuthorization();
    }
}
