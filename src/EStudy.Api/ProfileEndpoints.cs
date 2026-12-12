using EStudy.Application.Identity;

internal static class ProfileEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var profile = api.MapGroup("/profile").RequireAuthorization().NoStore();

        profile.MapGet(
            "/options",
            async (
                CurrentAccount account,
                LearningProfileUseCases useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.OptionsAsync(
                        await account.RequireAsync(ct),
                        ct
                    )
                )
        );

        profile.MapGet(
            "/me",
            async (
                CurrentAccount account,
                LearningProfileUseCases useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.GetAsync(await account.RequireAsync(ct), ct)
                )
        );

        profile.MapPost(
            "/me",
            async (
                LearningProfileInput input,
                CurrentAccount account,
                LearningProfileUseCases useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.SaveAsync(
                        await account.RequireAsync(ct),
                        input,
                        ct
                    )
                )
        );
    }
}
