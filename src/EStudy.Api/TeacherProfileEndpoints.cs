using EStudy.Application.Identity;

internal static class TeacherProfileEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var discovery = api.MapGroup("/catalog/teachers");
        NoStore(discovery);
        discovery.MapGet("", (string? search, string? level, int? page, TeacherPublicProfileUseCases service, CancellationToken ct) =>
            service.SearchAsync(search, level, page ?? 1, ct));
        discovery.MapGet("/{id:guid}", (Guid id, TeacherPublicProfileUseCases service, CancellationToken ct) => service.PublicAsync(id, ct));
        var own = api.MapGroup("/teacher/public-profile").RequireAuthorization();
        NoStore(own);
        own.MapGet("", async (TeacherPublicProfileUseCases service, CancellationToken ct) =>
            await service.OwnAsync(ct) is { } profile ? Results.Ok(profile) : Results.Text("null", "application/json"));
        own.MapPost("", (TeacherProfileEdit input, TeacherPublicProfileUseCases service, CancellationToken ct) => service.EditAsync(input, ct));
        own.MapPost("/submit", (TeacherProfileCommand input, TeacherPublicProfileUseCases service, CancellationToken ct) => service.SubmitAsync(input, ct));
        own.MapPost("/hide", (TeacherProfileCommand input, TeacherPublicProfileUseCases service, CancellationToken ct) => service.HideAsync(input, ct));
        var review = api.MapGroup("/admin/teacher-profiles").RequireAuthorization();
        NoStore(review);
        review.MapGet("", (int? page, TeacherPublicProfileUseCases service, CancellationToken ct) => service.QueueAsync(page ?? 1, ct));
        review.MapGet("/{id:guid}", (Guid id, TeacherPublicProfileUseCases service, CancellationToken ct) => service.DetailAsync(id, ct));
        review.MapPost("/{id:guid}/decision", (Guid id, TeacherProfileDecision input, TeacherPublicProfileUseCases service, CancellationToken ct) =>
            service.DecideAsync(id, input, ct));
    }
    private static void NoStore(RouteGroupBuilder group) => group.AddEndpointFilter(async (context, next) =>
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        return await next(context);
    });
}
