using EStudy.Application.Learning;

internal static class SessionEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var sessions = api.MapGroup("/sessions")
            .RequireAuthorization()
            .NoStore();

        sessions.MapPost(
            "",
            async (
                StartSessionInput input,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.StartAsync(
                        await account.RequireAsync(ct),
                        input.EnrollmentId,
                        input.LessonId,
                        input.Mode,
                        input.RequestKey,
                        input.ForceNew,
                        ct
                    )
                )
        );

        sessions.MapGet(
            "/{id:guid}",
            async (
                Guid id,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) => await useCases.GetAsync(await account.RequireAsync(ct), id, ct)
        );

        sessions.MapPost(
            "/{id:guid}/pause",
            async (
                Guid id,
                RevisionInput input,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.PauseAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    ct
                )
        );

        sessions.MapPost(
            "/{id:guid}/resume",
            async (
                Guid id,
                RevisionInput input,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.ResumeAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    ct
                )
        );

        sessions.MapPost(
            "/{id:guid}/answers",
            async (
                Guid id,
                SubmitAnswerInput input,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.SubmitAnswerAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.ExerciseId,
                    input.Revision,
                    input.RequestKey,
                    input.Answer,
                    ct
                )
        );

        sessions.MapPost(
            "/{id:guid}/exercises/{exerciseId:guid}/hint",
            async (
                Guid id,
                Guid exerciseId,
                LearningCommandInput input,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.RequestHintAsync(
                    await account.RequireAsync(ct),
                    id,
                    exerciseId,
                    input.Revision,
                    input.RequestKey,
                    ct
                )
        );

        sessions.MapPost(
            "/{id:guid}/exercises/{exerciseId:guid}/reveal",
            async (
                Guid id,
                Guid exerciseId,
                LearningCommandInput input,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.RevealAnswerAsync(
                    await account.RequireAsync(ct),
                    id,
                    exerciseId,
                    input.Revision,
                    input.RequestKey,
                    ct
                )
        );

        sessions.MapPost(
            "/{id:guid}/instructions/{blockId:guid}/acknowledge",
            async (
                Guid id,
                Guid blockId,
                LearningCommandInput input,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.AcknowledgeInstructionAsync(
                    await account.RequireAsync(ct),
                    id,
                    blockId,
                    input.Revision,
                    input.RequestKey,
                    ct
                )
        );

        sessions.MapPost(
            "/{id:guid}/complete",
            async (
                Guid id,
                LearningCommandInput input,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.CompleteAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    input.RequestKey,
                    ct
                )
        );

        sessions.MapGet(
            "/{id:guid}/result",
            async (
                Guid id,
                CurrentAccount account,
                SessionUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.GetResultAsync(
                    await account.RequireAsync(ct),
                    id,
                    ct
                )
        );
    }
}
