using System.Text.Json;
using EStudy.Application.Content;
using EStudy.Application.Learning;

internal static class StudioEndpoints
{
    internal static void Map(RouteGroupBuilder api, bool localDemo)
    {
        var studio = api.MapGroup("/studio/courses")
            .RequireAuthorization()
            .NoStore();

        studio.MapGet(
            "",
            async (
                CurrentAccount account,
                CourseDraftService useCases,
                CancellationToken ct
            ) => await useCases.OwnAsync(await account.RequireAsync(ct), ct)
        );

        studio.MapPost(
            "",
            async (
                CreateCourseRequest input,
                CurrentAccount account,
                CourseDraftService useCases,
                CancellationToken ct
            ) =>
                TypedResults.Ok(
                    await useCases.CreateAsync(
                        await account.RequireAsync(ct),
                        input.Title,
                        input.Level,
                        ct,
                        input.Summary,
                        input.Objective,
                        input.Topics,
                        localDemo ? 0 : input.PriceVnd
                    )
                )
        );

        studio.MapPost(
            "/{id:guid}/scoring",
            async (
                Guid id,
                JsonElement input,
                CurrentAccount account,
                CourseScoringService useCases,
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
                CourseScoringService useCases,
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
                ExpectedRevisionRequest input,
                CurrentAccount account,
                CoursePublicationService useCases,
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
                ExpectedRevisionRequest input,
                CurrentAccount account,
                CoursePublicationService useCases,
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
                AddCourseLessonRequest input,
                CurrentAccount account,
                CourseDraftService useCases,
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
                AddCourseSectionRequest input,
                CurrentAccount account,
                CourseDraftService useCases,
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
                RenameCourseSectionRequest input,
                CurrentAccount account,
                CourseDraftService useCases,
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
                ReorderCourseItemsRequest input,
                CurrentAccount account,
                CourseDraftService useCases,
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
                ReorderCourseItemsRequest input,
                CurrentAccount account,
                CourseDraftService useCases,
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
                UpdateCourseLessonRequest input,
                CurrentAccount account,
                CourseDraftService useCases,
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
                MoveCourseLessonRequest input,
                CurrentAccount account,
                CourseDraftService useCases,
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
                AddLessonInstructionRequest input,
                CurrentAccount account,
                LessonContentService useCases,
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
                ReorderCourseItemsRequest input,
                CurrentAccount account,
                LessonContentService useCases,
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
                AddCourseExerciseRequest input,
                CurrentAccount account,
                LessonContentService useCases,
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
                    normalizeTypingAnswer: localDemo
                )
        );

        studio.MapGet(
            "/{id:guid}/lessons/{lessonId:guid}/preview",
            async (
                Guid id,
                Guid lessonId,
                Guid revision,
                CurrentAccount account,
                DraftPreviewService useCases,
                CancellationToken ct
            ) =>
                TypedResults.Ok(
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
                SubmitDraftPreviewAnswerRequest input,
                CurrentAccount account,
                DraftPreviewService useCases,
                CancellationToken ct
            ) =>
                TypedResults.Ok(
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
                ExpectedRevisionRequest input,
                CurrentAccount account,
                CourseSubmissionService useCases,
                CancellationToken ct
            ) =>
                await useCases.SubmitAsync(
                    await account.RequireAsync(ct),
                    id,
                    input.Revision,
                    ct,
                    requireBankExercises: localDemo
                )
        );
    }
}
