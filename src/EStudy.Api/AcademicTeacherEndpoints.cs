using EStudy.Infrastructure.AcademicDemo;
using Demo = EStudy.Infrastructure.AcademicDemo.Contracts;

internal static class AcademicTeacherEndpoints
{
    internal static void Map(RouteGroupBuilder teacher)
    {
        teacher.MapGet(
            "",
            (
                HttpContext http,
                AcademicTeacherQueries queries,
                CancellationToken ct
            ) => queries.TeacherDashboardAsync(http.AcademicActor(), ct)
        );

        teacher.MapGet(
            "/report",
            (
                HttpContext http,
                DateOnly? start,
                DateOnly? end,
                Guid? courseVersionId,
                Guid? lessonId,
                string? courseStatus,
                AcademicTeacherQueries queries,
                CancellationToken ct
            ) =>
                queries.TeacherReportAsync(
                    http.AcademicActor(),
                    start,
                    end,
                    courseVersionId,
                    lessonId,
                    courseStatus,
                    ct
                )
        );

        teacher.MapGet(
            "/questions",
            (
                HttpContext http,
                string? q,
                string? level,
                string? skill,
                string? topic,
                bool? archived,
                int? page,
                AcademicQuestionBank bank,
                CancellationToken ct
            ) =>
                bank.ListAsync(
                    http.AcademicActor(),
                    q,
                    level,
                    skill,
                    topic,
                    archived ?? false,
                    page ?? 1,
                    ct
                )
        );

        teacher.MapPost(
            "/questions",
            (
                HttpContext http,
                Demo.QuestionInput input,
                AcademicQuestionBank bank,
                CancellationToken ct
            ) => bank.SaveAsync(http.AcademicActor(), null, input, ct)
        );

        teacher.MapPost(
            "/questions/select",
            (
                HttpContext http,
                Demo.QuestionSelection input,
                AcademicQuestionBank bank,
                CancellationToken ct
            ) => bank.SelectAsync(http.AcademicActor(), input, ct)
        );

        teacher.MapPost(
            "/questions/{id:guid}",
            (
                Guid id,
                HttpContext http,
                Demo.QuestionInput input,
                AcademicQuestionBank bank,
                CancellationToken ct
            ) => bank.SaveAsync(http.AcademicActor(), id, input, ct)
        );

        teacher.MapPost(
            "/questions/{id:guid}/clone",
            (
                Guid id,
                HttpContext http,
                Demo.QuestionCommand input,
                AcademicQuestionBank bank,
                CancellationToken ct
            ) => bank.CloneAsync(http.AcademicActor(), id, input, ct)
        );

        teacher.MapPost(
            "/questions/{id:guid}/archive",
            async (
                Guid id,
                HttpContext http,
                Demo.QuestionCommand input,
                AcademicQuestionBank bank,
                CancellationToken ct
            ) =>
            {
                await bank.ArchiveAsync(http.AcademicActor(), id, input, ct);
                return Results.NoContent();
            }
        );

        teacher.MapPost(
            "/courses/{versionId:guid}/lessons/{lessonId:guid}/quiz",
            (
                Guid versionId,
                Guid lessonId,
                HttpContext http,
                Demo.QuizInput input,
                AcademicQuestionBank bank,
                CancellationToken ct
            ) =>
                bank.SaveQuizAsync(
                    http.AcademicActor(),
                    versionId,
                    lessonId,
                    null,
                    input,
                    ct
                )
        );

        teacher.MapPost(
            "/courses/{versionId:guid}/lessons/{lessonId:guid}/quiz/{blockId:guid}",
            (
                Guid versionId,
                Guid lessonId,
                Guid blockId,
                HttpContext http,
                Demo.QuizInput input,
                AcademicQuestionBank bank,
                CancellationToken ct
            ) =>
                bank.SaveQuizAsync(
                    http.AcademicActor(),
                    versionId,
                    lessonId,
                    blockId,
                    input,
                    ct
                )
        );

        teacher.MapPost(
            "/profile",
            async (
                HttpContext http,
                Demo.DisplayNameInput input,
                AcademicAccounts accounts,
                CancellationToken ct
            ) =>
            {
                await accounts.RenameAsync(http.AcademicActor().Id, input, ct);
                return Results.NoContent();
            }
        );

        teacher.MapPost(
            "/courses/{id:guid}",
            async (
                Guid id,
                Demo.CourseEdit input,
                AcademicDraftEditor editor,
                CurrentAccount account,
                CancellationToken ct
            ) =>
            {
                await editor.EditDraftAsync(
                    await account.RequireAsync(ct),
                    id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );
    }
}
