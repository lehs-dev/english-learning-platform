using EStudy.Application.Content;
using EStudy.Application.Content.EditorialReview;
using EStudy.Application.Identity;

internal static class EditorialReviewEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin/courses").RequireAuthorization();

        admin.MapGet(
            "/published",
            async (
                int? page,
                string? q,
                HttpContext http,
                CurrentAccount account,
                CourseAvailabilityService useCases,
                IGovernedAdminRead read,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return await read.ExecuteAsync(
                    Permissions.Unpublish,
                    false,
                    async () =>
                        await useCases.ListAsync(
                            await account.RequireAsync(ct),
                            page ?? 1,
                            q,
                            ct
                        ),
                    ct
                );
            }
        );

        admin.MapPost(
            "/{id:guid}/takedown",
            async (
                Guid id,
                TakedownInput input,
                HttpContext http,
                CurrentAccount account,
                CourseAvailabilityService useCases,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return await useCases.TakeDownAsync(
                    await account.RequireAsync(ct),
                    id,
                    input,
                    ct
                );
            }
        );

        admin.MapPost(
            "/{id:guid}/restore",
            async (
                Guid id,
                RestorationInput input,
                HttpContext http,
                CurrentAccount account,
                CourseAvailabilityService useCases,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                await useCases.RestoreAsync(
                    await account.RequireAsync(ct),
                    id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );

        admin.MapGet(
            "/queue",
            async (
                string? status,
                int? page,
                int? pageSize,
                string? q,
                HttpContext http,
                CurrentAccount account,
                EditorialReviewService queue,
                IGovernedAdminRead read,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return await read.ExecuteAsync(
                    Permissions.Review,
                    false,
                    async () =>
                        await queue.ListAsync(
                            await account.RequireAsync(ct),
                            status,
                            page ?? 1,
                            pageSize ?? 20,
                            ct,
                            q
                        ),
                    ct
                );
            }
        );

        admin.MapGet(
            "/{id:guid}/review-detail",
            async (
                Guid id,
                Guid revision,
                Guid? requestId,
                HttpContext http,
                CurrentAccount account,
                EditorialReviewService queue,
                IGovernedAdminRead read,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return await read.ExecuteAsync(
                    Permissions.Review,
                    false,
                    async () =>
                        await queue.DetailAsync(
                            await account.RequireAsync(ct),
                            id,
                            revision,
                            requestId,
                            ct
                        ),
                    ct
                );
            }
        );

        admin.MapGet(
            "",
            (
                CurrentAccount account,
                EditorialReviewService useCases,
                IGovernedAdminRead read,
                CancellationToken ct
            ) =>
                read.ExecuteAsync(
                    Permissions.Review,
                    false,
                    async () =>
                        await useCases.PendingAsync(
                            await account.RequireAsync(ct),
                            ct
                        ),
                    ct
                )
        );

        admin.MapPost(
            "/{id:guid}/approve",
            async (
                Guid id,
                DecideEditorialReviewRequest input,
                CurrentAccount account,
                EditorialDecisionService useCases,
                CancellationToken ct
            ) =>
                await useCases.ApproveAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    ct,
                    input.ReviewRequestId
                )
        );

        admin.MapPost(
            "/{id:guid}/review-assignment",
            async (
                Guid id,
                AssignEditorialReviewerRequest input,
                CurrentAccount account,
                IEditorialAssignments assignments,
                CancellationToken ct
            ) =>
                Results.Ok(
                    new
                    {
                        assignmentRevision = await assignments.AssignAsync(
                            await account.RequireAsync(ct),
                            id,
                            input,
                            ct
                        ),
                    }
                )
        );

        admin.MapPost(
            "/{id:guid}/return",
            async (
                Guid id,
                ReturnCourseForChangesRequest input,
                CurrentAccount account,
                EditorialDecisionService useCases,
                CancellationToken ct
            ) =>
                await useCases.ReturnAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    input.Note,
                    ct,
                    input.ReviewRequestId
                )
        );

        admin.MapPost(
            "/{id:guid}/publish",
            async (
                Guid id,
                PublishCourseVersionRequest input,
                CurrentAccount account,
                CoursePublicationService useCases,
                CancellationToken ct
            ) =>
                await useCases.PublishAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    ct,
                    input.ReviewRequestId,
                    input.ExpectedActiveVersionId
                )
        );
    }
}
