using EStudy.Application.Identity;

internal static class TeacherPartnershipEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var teacherApplications = api.MapGroup("/teacher-applications")
            .RequireAuthorization()
            .NoStore();

        teacherApplications.MapGet(
            "/me",
            async (
                CurrentAccount account,
                TeacherApplicationUseCases useCases,
                CancellationToken ct
            ) => await useCases.GetAsync(await account.RequireAsync(ct), ct)
        );

        teacherApplications.MapPost(
            "/me",
            async (
                TeacherApplicationInput input,
                CurrentAccount account,
                TeacherApplicationUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.SubmitAsync(
                    await account.RequireAsync(ct),
                    input,
                    ct
                )
        );

        var teacherReview = api.MapGroup("/admin/teacher-applications")
            .RequireAuthorization()
            .NoStore();

        teacherReview.MapGet(
            "",
            (
                int? page,
                CurrentAccount account,
                TeacherApplicationUseCases useCases,
                IGovernedAdminRead read,
                CancellationToken ct
            ) =>
                read.ExecuteAsync(
                    Permissions.TeacherApplicationReview,
                    true,
                    async () =>
                        await useCases.QueueAsync(
                            await account.RequireAsync(ct),
                            page ?? 1,
                            ct
                        ),
                    ct
                )
        );

        teacherReview.MapGet(
            "/{id:guid}",
            (
                Guid id,
                CurrentAccount account,
                TeacherApplicationUseCases useCases,
                IGovernedAdminRead read,
                CancellationToken ct
            ) =>
                read.ExecuteAsync(
                    Permissions.TeacherApplicationReview,
                    true,
                    async () =>
                        await useCases.DetailAsync(
                            await account.RequireAsync(ct),
                            id,
                            ct
                        ),
                    ct
                )
        );

        teacherReview.MapPost(
            "/{id:guid}/reject",
            (
                Guid id,
                TeacherDecisionInput input,
                TeacherPartnershipUseCases partnership,
                CancellationToken ct
            ) => partnership.DecideAsync(id, input, false, ct)
        );

        teacherReview.MapPost(
            "/{id:guid}/approve",
            (
                Guid id,
                TeacherDecisionInput input,
                TeacherPartnershipUseCases partnership,
                CancellationToken ct
            ) => partnership.DecideAsync(id, input, true, ct)
        );

        var partnershipGroup = api.MapGroup("/teacher")
            .RequireAuthorization()
            .NoStore();

        partnershipGroup.MapGet(
            "/partnership",
            (TeacherPartnershipUseCases service, CancellationToken ct) =>
                service.ReadAsync(ct)
        );

        partnershipGroup
            .MapPost(
                "/activate",
                (
                    TeacherActivationInput input,
                    TeacherPartnershipUseCases service,
                    CancellationToken ct
                ) => service.ActivateAsync(input, ct)
            )
            .RequireRateLimiting("credentials");

        partnershipGroup.MapGet(
            "/workspace",
            (TeacherPartnershipUseCases service, CancellationToken ct) =>
                service.WorkspaceAsync(ct)
        );

        partnershipGroup
            .MapPost(
                "/recovery-email/start",
                async (
                    TeacherRecoveryInput input,
                    TeacherRecoveryUseCases service,
                    CancellationToken ct
                ) =>
                {
                    await service.BeginAsync(input, ct);
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("forgot-password");

        partnershipGroup
            .MapPost(
                "/recovery-email/confirm",
                async (
                    TeacherRecoveryConfirmInput input,
                    TeacherRecoveryUseCases service,
                    CancellationToken ct
                ) =>
                {
                    await service.ConfirmAsync(input, ct);
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("confirmation");
    }
}
