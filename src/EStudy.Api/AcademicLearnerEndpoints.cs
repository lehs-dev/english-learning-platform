using EStudy.Infrastructure.AcademicDemo;
using Demo = EStudy.Infrastructure.AcademicDemo.Contracts;

internal static class AcademicLearnerEndpoints
{
    internal static void Map(RouteGroupBuilder learner)
    {
        learner.MapGet(
            "/home",
            (HttpContext http, StudyDashboard study, CancellationToken ct) =>
                study.DashboardAsync(http.AcademicActor().Id, ct)
        );

        learner.MapGet(
            "/dictionary",
            (
                string? q,
                string? language,
                AcademicVocabulary vocabulary,
                CancellationToken ct
            ) => vocabulary.DictionaryAsync(q, language, ct)
        );

        learner
            .MapPost(
                "/speech",
                async (Demo.Input input, CancellationToken ct) =>
                    Results.File(
                        await AcademicSpeech.SynthesizeAsync(input, ct),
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
                AcademicMaterials materials,
                CancellationToken ct
            ) =>
                materials.LearnerLessonsAsync(
                    http.AcademicActor().Id,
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
                AcademicVocabulary vocabulary,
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
            (HttpContext http, StudyBank study, CancellationToken ct) =>
                study.VocabularyOverviewAsync(http.AcademicActor().Id, ct)
        );

        learner.MapGet(
            "/curriculum-vocabulary/{groupId:guid}",
            (
                Guid groupId,
                HttpContext http,
                StudyCurriculum study,
                CancellationToken ct
            ) =>
                study.CurriculumVocabularyAsync(
                    http.AcademicActor().Id,
                    groupId,
                    ct
                )
        );

        learner.MapPost(
            "/profile",
            async (
                HttpContext http,
                Demo.Preferences input,
                StudyProfiles study,
                CancellationToken ct
            ) =>
            {
                await study.SavePreferencesAsync(
                    http.AcademicActor().Id,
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
                StudyAvatars study,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "private, no-store";
                http.Response.Headers["X-Content-Type-Options"] = "nosniff";
                var content = await study.ReadAvatarAsync(
                    http.AcademicActor().Id,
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
                StudyAvatars study,
                CancellationToken ct
            ) =>
            {
                await study.UploadAvatarAsync(
                    http.AcademicActor().Id,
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
                Demo.AvatarChange input,
                StudyAvatars study,
                CancellationToken ct
            ) =>
            {
                await study.RemoveAvatarAsync(
                    http.AcademicActor().Id,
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
                StudyProfiles study,
                CancellationToken ct
            ) =>
            {
                await study.CheckInAsync(http.AcademicActor().Id, ct);
                return Results.NoContent();
            }
        );

        learner.MapPost(
            "/bank",
            async (
                HttpContext http,
                Demo.BankInput input,
                StudyBank study,
                CancellationToken ct
            ) =>
            {
                await study.SaveBankAsync(http.AcademicActor().Id, input, ct);
                return Results.NoContent();
            }
        );

        learner.MapPost(
            "/sessions",
            (
                HttpContext http,
                Demo.StartInput input,
                StudySessions study,
                CancellationToken ct
            ) => study.StartAsync(http.AcademicActor().Id, input, ct)
        );

        learner.MapPost(
            "/sessions/{id:guid}",
            (
                Guid id,
                HttpContext http,
                Demo.SessionInput input,
                StudySessions study,
                CancellationToken ct
            ) => study.UpdateAsync(http.AcademicActor().Id, id, input, ct)
        );

        learner.MapGet(
            "/history/{id:guid}",
            (
                Guid id,
                HttpContext http,
                StudyHistory study,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "private, no-store";
                return study.HistoryDetailAsync(
                    http.AcademicActor().Id,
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
                StudyHistory study,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "private, no-store";
                return study.HistoryAsync(
                    http.AcademicActor().Id,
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
