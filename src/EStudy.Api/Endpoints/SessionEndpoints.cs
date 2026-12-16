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
                StartCourseSessionRequest input,
                CurrentAccount account,
                CourseSessionStartService starting,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await starting.StartAsync(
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
                CourseSessionLifecycleService lifecycle,
                CancellationToken ct
            ) =>
                await lifecycle.GetAsync(await account.RequireAsync(ct), id, ct)
        );

        sessions.MapPost(
            "/{id:guid}/pause",
            async (
                Guid id,
                ExpectedRevisionRequest input,
                CurrentAccount account,
                CourseSessionLifecycleService lifecycle,
                CancellationToken ct
            ) =>
                await lifecycle.PauseAsync(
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
                ExpectedRevisionRequest input,
                CurrentAccount account,
                CourseSessionLifecycleService lifecycle,
                CancellationToken ct
            ) =>
                await lifecycle.ResumeAsync(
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
                SubmitCourseAnswerRequest input,
                CurrentAccount account,
                CourseSessionAnswerService answers,
                CancellationToken ct
            ) =>
                await answers.SubmitAnswerAsync(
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
                CourseSessionActionRequest input,
                CurrentAccount account,
                CourseSessionAssistanceService assistance,
                CancellationToken ct
            ) =>
                await assistance.RequestHintAsync(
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
                CourseSessionActionRequest input,
                CurrentAccount account,
                CourseSessionAssistanceService assistance,
                CancellationToken ct
            ) =>
                await assistance.RevealAnswerAsync(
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
                CourseSessionActionRequest input,
                CurrentAccount account,
                CourseSessionCompletionService completion,
                CancellationToken ct
            ) =>
                await completion.AcknowledgeInstructionAsync(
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
                CourseSessionActionRequest input,
                CurrentAccount account,
                CourseSessionCompletionService completion,
                CancellationToken ct
            ) =>
                await completion.CompleteAsync(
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
                CourseSessionCompletionService completion,
                CancellationToken ct
            ) =>
                await completion.GetResultAsync(
                    await account.RequireAsync(ct),
                    id,
                    ct
                )
        );
    }
}
