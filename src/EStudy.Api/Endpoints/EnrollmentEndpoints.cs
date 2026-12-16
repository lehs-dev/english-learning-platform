using EStudy.Application.Learning;

internal static class EnrollmentEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var enrollments = api.MapGroup("/enrollments").RequireAuthorization();

        enrollments.MapPost(
            "",
            async (
                EnrollInCourseRequest input,
                CurrentAccount account,
                EnrollmentService useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.EnrollAsync(
                        await account.RequireAsync(ct),
                        input.CourseVersionId,
                        ct,
                        input.ExpectedAccountId
                    )
                )
        );

        enrollments.MapGet(
            "",
            async (
                CurrentAccount account,
                EnrollmentService useCases,
                CancellationToken ct
            ) => await useCases.ListAsync(await account.RequireAsync(ct), ct)
        );

        enrollments.MapGet(
            "/{courseVersionId:guid}",
            async (
                Guid courseVersionId,
                bool? includePinned,
                HttpContext context,
                CurrentAccount account,
                EnrollmentService useCases,
                CancellationToken ct
            ) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return await useCases.GetForVersionAsync(
                    await account.RequireAsync(ct),
                    courseVersionId,
                    ct,
                    includePinned == true
                );
            }
        );

        enrollments.MapGet(
            "/{courseVersionId:guid}/outline",
            async (
                Guid courseVersionId,
                HttpContext context,
                CurrentAccount account,
                EnrollmentService useCases,
                CancellationToken ct
            ) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return await useCases.OutlineAsync(
                    await account.RequireAsync(ct),
                    courseVersionId,
                    ct
                );
            }
        );
    }
}
