using EStudy.Application.Common;

internal sealed class TeacherWorkspaceFilter(bool academicDemo)
    : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var http = context.HttpContext;
        if (
            http.User.Identity?.IsAuthenticated == true
            && !IsTeacherPath(http.Request.Path)
        )
        {
            var account =
                http.RequestServices.GetRequiredService<CurrentAccount>();
            if (
                await account.FindAsync(http.RequestAborted) is
                { AccountKind: "Teacher" }
            )
                throw new UseCaseException(
                    403,
                    "identity.teacher_workspace_only",
                    "Teacher workspace is required."
                );
        }

        return await next(context);
    }

    private bool IsTeacherPath(PathString path) =>
        path.StartsWithSegments("/api/v1/auth")
        || path.StartsWithSegments("/api/v1/teacher")
        || path.StartsWithSegments("/api/v1/studio")
        || path.StartsWithSegments("/api/v1/catalog")
        || (
            academicDemo
            && path.StartsWithSegments("/api/v1/lesson-discussions")
        );
}
