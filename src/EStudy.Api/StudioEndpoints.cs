using System.Text.Json;
using EStudy.Application.Content;
using EStudy.Application.Learning;

internal static class StudioEndpoints
{
    internal static void Map(RouteGroupBuilder api, bool academicDemo)
    {
        var studio = api.MapGroup("/studio/courses")
            .RequireAuthorization()
            .NoStore();

        studio.MapGet(
            "",
            async (
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) => await useCases.OwnAsync(await account.RequireAsync(ct), ct)
        );

        studio.MapPost(
            "",
            async (
                CreateCourse input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.CreateAsync(
                        await account.RequireAsync(ct),
                        input.Title,
                        input.Level,
                        ct,
                        input.Summary,
                        input.Objective,
                        input.Topics,
                        academicDemo ? 0 : input.PriceVnd
                    )
                )
        );

        studio.MapPost(
            "/{id:guid}/scoring",
            async (
                Guid id,
                JsonElement input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
            {
                var command = ScoringPolicyInput.ParseOverride(input);
                return await useCases.ConfigureScoringAsync(
                    await account.RequireAsync(ct),
                    id,
                    null,
                    command.AccountId,
                    command.Revision,
                    command.Threshold,
                    ct
                );
            }
        );

        studio.MapPost(
            "/{id:guid}/lessons/{lessonId:guid}/scoring",
            async (
                Guid id,
                Guid lessonId,
                JsonElement input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
            {
                var command = ScoringPolicyInput.ParseOverride(input);
                return await useCases.ConfigureScoringAsync(
                    await account.RequireAsync(ct),
                    id,
                    lessonId,
                    command.AccountId,
                    command.Revision,
                    command.Threshold,
                    ct
                );
            }
        );

        studio.MapPost(
            "/{id:guid}/clone",
            async (
                Guid id,
                RevisionInput input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                Results.Json(
                    await useCases.CloneAsync(
                        await account.RequireAsync(ct),
                        id,
                        input.Revision,
                        ct
                    ),
                    statusCode: StatusCodes.Status201Created
                )
        );

        studio.MapPost(
            "/{id:guid}/archive",
            async (
                Guid id,
                RevisionInput input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.ArchiveAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    ct
                )
        );

        studio.MapPost(
            "/{id:guid}/lessons",
            async (
                Guid id,
                AddLesson input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.AddLessonAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    input.Title,
                    input.Instruction,
                    ct,
                    input.SectionId
                )
        );

        studio.MapPost(
            "/{id:guid}/sections",
            async (
                Guid id,
                AddSection input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.AddSectionAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    input.Title,
                    input.Objective,
                    ct
                )
        );

        studio.MapPost(
            "/{id:guid}/sections/{sectionId:guid}/rename",
            async (
                Guid id,
                Guid sectionId,
                RenameSection input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.RenameSectionAsync(
                    await account.RequireAsync(ct),
                    id,
                    sectionId,
                    input.Revision,
                    input.Title,
                    input.Objective,
                    ct
                )
        );

        studio.MapPost(
            "/{id:guid}/sections/reorder",
            async (
                Guid id,
                ReorderInput input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.ReorderSectionsAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    input.Ids,
                    ct
                )
        );

        studio.MapPost(
            "/{id:guid}/sections/{sectionId:guid}/lessons/reorder",
            async (
                Guid id,
                Guid sectionId,
                ReorderInput input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.ReorderLessonsAsync(
                    await account.RequireAsync(ct),
                    id,
                    sectionId,
                    input.Revision,
                    input.Ids,
                    ct
                )
        );

        studio.MapPost(
            "/{id:guid}/lessons/{lessonId:guid}/edit",
            async (
                Guid id,
                Guid lessonId,
                EditLesson input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.EditLessonAsync(
                    await account.RequireAsync(ct),
                    id,
                    lessonId,
                    input.Revision,
                    input.Title,
                    input.Instruction,
                    ct
                )
        );

        studio.MapPost(
            "/{id:guid}/lessons/{lessonId:guid}/move",
            async (
                Guid id,
                Guid lessonId,
                MoveLesson input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.MoveLessonAsync(
                    await account.RequireAsync(ct),
                    id,
                    lessonId,
                    input.Revision,
                    input.SectionId,
                    input.Position,
                    ct
                )
        );

        studio.MapPost(
            "/{id:guid}/lessons/{lessonId:guid}/instruction-blocks",
            async (
                Guid id,
                Guid lessonId,
                AddInstructionBlock input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.AddInstructionBlockAsync(
                    await account.RequireAsync(ct),
                    id,
                    lessonId,
                    input.Revision,
                    input.Text,
                    ct,
                    input.RequiresAcknowledgment
                )
        );

        studio.MapPost(
            "/{id:guid}/lessons/{lessonId:guid}/blocks/reorder",
            async (
                Guid id,
                Guid lessonId,
                ReorderInput input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.ReorderBlocksAsync(
                    await account.RequireAsync(ct),
                    id,
                    lessonId,
                    input.Revision,
                    input.Ids,
                    ct
                )
        );

        studio.MapPost(
            "/{id:guid}/lessons/{lessonId:guid}/exercises",
            async (
                Guid id,
                Guid lessonId,
                AddExercise input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.AddExerciseAsync(
                    await account.RequireAsync(ct),
                    id,
                    lessonId,
                    input.Revision,
                    input.Type,
                    input.Prompt.GetRawText(),
                    input.Answer.GetRawText(),
                    input.Feedback,
                    input.MaxPoints,
                    input.Required,
                    ct,
                    input.Hint,
                    normalizeTypingAnswer: academicDemo
                )
        );

        studio.MapGet(
            "/{id:guid}/lessons/{lessonId:guid}/preview",
            async (
                Guid id,
                Guid lessonId,
                Guid revision,
                CurrentAccount account,
                DraftPreviewUseCases useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.GetAsync(
                        await account.RequireAsync(ct),
                        id,
                        lessonId,
                        revision,
                        ct
                    )
                )
        );

        studio.MapPost(
            "/{id:guid}/lessons/{lessonId:guid}/preview/exercises/{exerciseId:guid}/submit",
            async (
                Guid id,
                Guid lessonId,
                Guid exerciseId,
                DraftPreviewAnswer input,
                CurrentAccount account,
                DraftPreviewUseCases useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.SubmitAsync(
                        await account.RequireAsync(ct),
                        id,
                        lessonId,
                        input.Revision,
                        exerciseId,
                        input.Answer,
                        ct
                    )
                )
        );

        studio.MapPost(
            "/{id:guid}/submit",
            async (
                Guid id,
                RevisionInput input,
                CurrentAccount account,
                CourseUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.SubmitAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    ct,
                    requireBankExercises: academicDemo
                )
        );
    }
}
