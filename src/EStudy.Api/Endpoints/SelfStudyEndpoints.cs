using EStudy.Application.Content.Materials;
using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Application.Speech;

internal static class SelfStudyEndpoints
{
    internal static void Map(RouteGroupBuilder learner)
    {
        learner.MapGet(
            "/home",
            (
                HttpContext http,
                IStudyDashboardQuery study,
                CancellationToken ct
            ) => study.DashboardAsync(http.WorkspaceActor().Id, ct)
        );

        learner.MapGet(
            "/dictionary",
            (
                string? q,
                string? language,
                IVocabularyLibraryQueries vocabulary,
                CancellationToken ct
            ) => vocabulary.DictionaryAsync(q, language, ct)
        );

        learner
            .MapPost(
                "/speech",
                async (
                    SynthesizeSpeechRequest input,
                    ISpeechSynthesizer speech,
                    CancellationToken ct
                ) =>
                    Results.File(
                        await speech.SynthesizeAsync(input, ct),
                        "audio/wav"
                    )
            )
            .WithMetadata(
                new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(
                    32 * 1024
                )
            )
            .RequireRateLimiting("demo-speech");

        learner.MapGet(
            "/study-materials",
            (
                HttpContext http,
                string? module,
                IStudyMaterialQueries materials,
                CancellationToken ct
            ) =>
                materials.LearnerLessonsAsync(
                    http.WorkspaceActor().Id,
                    module,
                    ct
                )
        );

        learner.MapGet(
            "/vocabulary",
            (
                string? bank,
                string? level,
                string? topic,
                string? q,
                string? language,
                int? page,
                IVocabularyLibraryQueries vocabulary,
                CancellationToken ct
            ) =>
                vocabulary.PageAsync(
                    bank,
                    level,
                    topic,
                    q,
                    language,
                    page ?? 1,
                    ct
                )
        );

        learner.MapGet(
            "/vocabulary/overview",
            (
                HttpContext http,
                IVocabularyBankQueries study,
                CancellationToken ct
            ) => study.VocabularyOverviewAsync(http.WorkspaceActor().Id, ct)
        );

        learner.MapGet(
            "/curriculum-vocabulary/{groupId:guid}",
            (
                Guid groupId,
                HttpContext http,
                ICurriculumStudyQueries study,
                CancellationToken ct
            ) =>
                study.CurriculumVocabularyAsync(
                    http.WorkspaceActor().Id,
                    groupId,
                    ct
                )
        );

        learner.MapPost(
            "/profile",
            async (
                HttpContext http,
                StudyPreferences input,
                ILearnerStudyPreferences study,
                CancellationToken ct
            ) =>
            {
                await study.SavePreferencesAsync(
                    http.WorkspaceActor().Id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );

        learner.MapGet(
            "/profile/avatar",
            async (
                HttpContext http,
                ILearnerAvatarStorage study,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "private, no-store";
                http.Response.Headers["X-Content-Type-Options"] = "nosniff";
                var content = await study.ReadAvatarAsync(
                    http.WorkspaceActor().Id,
                    ct
                );
                return content is null
                    ? Results.NoContent()
                    : Results.File(content, "image/png");
            }
        );

        learner.MapPost(
            "/profile/avatar",
            async (
                Guid expectedAccountId,
                Guid? expectedRevision,
                HttpContext http,
                ILearnerAvatarStorage study,
                CancellationToken ct
            ) =>
            {
                await study.UploadAvatarAsync(
                    http.WorkspaceActor().Id,
                    new(expectedAccountId, expectedRevision),
                    http.Request.ContentType,
                    http.Request.ContentLength,
                    http.Request.Body,
                    ct
                );
                return Results.NoContent();
            }
        );

        learner.MapPost(
            "/profile/avatar/remove",
            async (
                HttpContext http,
                ChangeLearnerAvatarRequest input,
                ILearnerAvatarStorage study,
                CancellationToken ct
            ) =>
            {
                await study.RemoveAvatarAsync(
                    http.WorkspaceActor().Id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );

        learner.MapPost(
            "/check-in",
            async (
                HttpContext http,
                IStudyAttendance study,
                CancellationToken ct
            ) =>
            {
                await study.CheckInAsync(http.WorkspaceActor().Id, ct);
                return Results.NoContent();
            }
        );

        learner.MapPost(
            "/bank",
            async (
                HttpContext http,
                SaveVocabularyBankRequest input,
                IVocabularyBankCommands study,
                CancellationToken ct
            ) =>
            {
                await study.SaveBankAsync(http.WorkspaceActor().Id, input, ct);
                return Results.NoContent();
            }
        );

        learner.MapPost(
            "/sessions",
            (
                HttpContext http,
                StartStudySessionRequest input,
                StudySessionService study,
                CancellationToken ct
            ) => study.StartAsync(http.WorkspaceActor().Id, input, ct)
        );

        learner.MapPost(
            "/sessions/{id:guid}",
            (
                Guid id,
                HttpContext http,
                UpdateStudySessionRequest input,
                StudySessionService study,
                CancellationToken ct
            ) => study.UpdateAsync(http.WorkspaceActor().Id, id, input, ct)
        );

        learner.MapGet(
            "/history/{id:guid}",
            (
                Guid id,
                HttpContext http,
                IStudyHistoryQueries study,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "private, no-store";
                return study.HistoryDetailAsync(
                    http.WorkspaceActor().Id,
                    id,
                    ct
                );
            }
        );

        learner.MapGet(
            "/history",
            (
                HttpContext http,
                int? page,
                int? pageSize,
                bool? details,
                string? module,
                string? scope,
                string? activity,
                string? mode,
                IStudyHistoryQueries study,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "private, no-store";
                return study.HistoryAsync(
                    http.WorkspaceActor().Id,
                    page ?? 1,
                    pageSize ?? 20,
                    details == true,
                    module,
                    scope,
                    activity,
                    mode,
                    ct
                );
            }
        );
    }
}
