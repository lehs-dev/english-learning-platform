using EStudy.Application.Analytics.Teaching;
using EStudy.Application.Content.Authoring;
using EStudy.Application.Content.QuestionBank;
using EStudy.Application.Identity.Accounts;

internal static class TeachingWorkspaceEndpoints
{
    internal static void Map(RouteGroupBuilder teacher)
    {
        teacher.MapGet(
            "",
            (
                HttpContext http,
                TeacherDashboardService dashboard,
                CancellationToken ct
            ) => dashboard.ReadAsync(http.WorkspaceActor(), ct)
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
                TimeProvider clock,
                TeacherReportService report,
                CancellationToken ct
            ) =>
                report.ReadAsync(
                    http.WorkspaceActor().Id,
                    TeacherReportFilter.Create(
                        start,
                        end,
                        courseVersionId,
                        lessonId,
                        courseStatus,
                        clock.GetUtcNow()
                    ),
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
                IQuestionBankQueries bank,
                CancellationToken ct
            ) =>
                bank.ListAsync(
                    http.WorkspaceActor(),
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
                SaveQuestionRequest input,
                IQuestionBankCommands bank,
                CancellationToken ct
            ) => bank.SaveAsync(http.WorkspaceActor(), null, input, ct)
        );

        teacher.MapPost(
            "/questions/select",
            (
                HttpContext http,
                SelectQuizQuestionsRequest input,
                IQuestionBankQueries bank,
                CancellationToken ct
            ) => bank.SelectAsync(http.WorkspaceActor(), input, ct)
        );

        teacher.MapPost(
            "/questions/{id:guid}",
            (
                Guid id,
                HttpContext http,
                SaveQuestionRequest input,
                IQuestionBankCommands bank,
                CancellationToken ct
            ) => bank.SaveAsync(http.WorkspaceActor(), id, input, ct)
        );

        teacher.MapPost(
            "/questions/{id:guid}/clone",
            (
                Guid id,
                HttpContext http,
                ChangeQuestionStateRequest input,
                IQuestionBankCommands bank,
                CancellationToken ct
            ) => bank.CloneAsync(http.WorkspaceActor(), id, input, ct)
        );

        teacher.MapPost(
            "/questions/{id:guid}/archive",
            async (
                Guid id,
                HttpContext http,
                ChangeQuestionStateRequest input,
                IQuestionBankCommands bank,
                CancellationToken ct
            ) =>
            {
                await bank.ArchiveAsync(http.WorkspaceActor(), id, input, ct);
                return Results.NoContent();
            }
        );

        teacher.MapPost(
            "/courses/{versionId:guid}/lessons/{lessonId:guid}/quiz",
            (
                Guid versionId,
                Guid lessonId,
                HttpContext http,
                SaveQuizRequest input,
                ICourseQuizAuthoring bank,
                CancellationToken ct
            ) =>
                bank.SaveQuizAsync(
                    http.WorkspaceActor(),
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
                SaveQuizRequest input,
                ICourseQuizAuthoring bank,
                CancellationToken ct
            ) =>
                bank.SaveQuizAsync(
                    http.WorkspaceActor(),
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
                ChangeDisplayNameRequest input,
                IAccountProfile accounts,
                CancellationToken ct
            ) =>
            {
                await accounts.RenameAsync(http.WorkspaceActor().Id, input, ct);
                return Results.NoContent();
            }
        );

        teacher.MapPost(
            "/courses/{id:guid}",
            async (
                Guid id,
                EditCourseDraftRequest input,
                ICourseDraftEditor editor,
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
