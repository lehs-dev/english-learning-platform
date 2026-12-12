using EStudy.Application.Identity;

internal static class TeacherProfileEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var discovery = api.MapGroup("/catalog/teachers");
        NoStore(discovery);

        discovery.MapGet(
            "",
            (
                string? search,
                string? level,
                int? page,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) => service.SearchAsync(search, level, page ?? 1, ct)
        );

        discovery.MapGet(
            "/{id:guid}",
            (
                Guid id,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) => service.PublicAsync(id, ct)
        );

        discovery.MapGet(
            "/{id:guid}/avatar",
            async (
                Guid id,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) =>
                Results.File(
                    await service.PublicAvatarAsync(id, ct),
                    "image/png"
                )
        );

        var own = api.MapGroup("/teacher/public-profile")
            .RequireAuthorization();
        NoStore(own);

        own.MapGet(
                "",
                async (
                    TeacherPublicProfileService service,
                    CancellationToken ct
                ) =>
                    TypedResults.Json<TeacherProfileView?>(
                        await service.OwnAsync(ct)
                    )
            )
            .Produces<TeacherProfileView>()
            .WithMetadata(new NullableJsonResponseMetadata());

        own.MapGet(
                "/suggestions",
                async (
                    TeacherPublicProfileService service,
                    CancellationToken ct
                ) =>
                    TypedResults.Json<TeacherProfileSuggestions?>(
                        await service.SuggestionsAsync(ct)
                    )
            )
            .Produces<TeacherProfileSuggestions>()
            .WithMetadata(new NullableJsonResponseMetadata());

        own.MapPost(
            "",
            (
                TeacherProfileEdit input,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) => service.EditAsync(input, ct)
        );

        own.MapPost(
            "/submit",
            (
                TeacherProfileCommand input,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) => service.SubmitAsync(input, ct)
        );

        own.MapPost(
            "/hide",
            (
                TeacherProfileCommand input,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) => service.HideAsync(input, ct)
        );

        own.MapGet(
            "/avatar",
            async (
                bool? approved,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) =>
                Results.File(
                    await service.OwnAvatarAsync(approved == true, ct),
                    "image/png"
                )
        );

        own.MapPost(
            "/avatar",
            (
                Guid expectedAccountId,
                Guid expectedRevision,
                HttpContext http,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) =>
                service.ChangeAvatarAsync(
                    new(expectedAccountId, expectedRevision),
                    http.Request.Body,
                    http.Request.ContentType,
                    http.Request.ContentLength,
                    ct
                )
        );

        own.MapPost(
            "/avatar/remove",
            (
                TeacherProfileCommand input,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) => service.ChangeAvatarAsync(input, null, null, null, ct)
        );

        var review = api.MapGroup("/admin/teacher-profiles")
            .RequireAuthorization();
        NoStore(review);

        review.MapGet(
            "",
            (
                int? page,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) => service.QueueAsync(page ?? 1, ct)
        );

        review.MapGet(
            "/{id:guid}",
            (
                Guid id,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) => service.DetailAsync(id, ct)
        );

        review.MapGet(
            "/{id:guid}/avatar",
            async (
                Guid id,
                bool? approved,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) =>
                Results.File(
                    await service.ReviewAvatarAsync(id, approved == true, ct),
                    "image/png"
                )
        );

        review.MapPost(
            "/{id:guid}/decision",
            (
                Guid id,
                TeacherProfileDecision input,
                TeacherPublicProfileService service,
                CancellationToken ct
            ) => service.DecideAsync(id, input, ct)
        );
    }

    private static void NoStore(RouteGroupBuilder group) =>
        group.AddEndpointFilter(
            async (context, next) =>
            {
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                context.HttpContext.Response.Headers["X-Content-Type-Options"] =
                    "nosniff";
                return await next(context);
            }
        );
}
