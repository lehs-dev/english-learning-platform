using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.AcademicDemo;
using Demo = EStudy.Infrastructure.AcademicDemo.Contracts;

internal static class AcademicAdminEndpoints
{
    internal static void Map(RouteGroupBuilder admin)
    {
        admin.MapGet(
            "",
            (
                HttpContext http,
                AcademicAdminQueries queries,
                CancellationToken ct
            ) => queries.AdminDashboardAsync(http.AcademicActor(), ct)
        );

        var reports = admin
            .MapGroup("")
            .AddEndpointFilter(
                (context, next) =>
                {
                    if (
                        !context
                            .HttpContext.AcademicActor()
                            .Has(Permissions.Review)
                    )
                        throw new UseCaseException(
                            403,
                            "academic.admin_report_forbidden",
                            "Bạn không có quyền xem báo cáo quản trị."
                        );
                    return next(context);
                }
            );

        reports.MapGet(
            "/courses",
            (
                string? q,
                string? status,
                DateOnly? start,
                DateOnly? end,
                string? sort,
                int? page,
                AcademicAdminQueries queries,
                CancellationToken ct
            ) =>
                queries.AdminCourseRecordsAsync(
                    q,
                    status,
                    start,
                    end,
                    sort,
                    page ?? 1,
                    ct
                )
        );

        reports.MapGet(
            "/enrollments",
            (
                string? q,
                string? status,
                string? source,
                DateOnly? start,
                DateOnly? end,
                string? sort,
                int? page,
                AcademicAdminQueries queries,
                CancellationToken ct
            ) =>
                queries.AdminEnrollmentRecordsAsync(
                    q,
                    status,
                    source,
                    start,
                    end,
                    sort,
                    page ?? 1,
                    ct
                )
        );

        reports.MapGet(
            "/analytics",
            (int? days, AcademicAdminReports service, CancellationToken ct) =>
                service.AnalyticsAsync(days ?? 7, ct)
        );

        reports.MapGet(
            "/audit",
            (
                string? action,
                Guid? targetId,
                DateOnly? day,
                int? page,
                AcademicAdminReports service,
                CancellationToken ct
            ) => service.ReadAuditAsync(action, targetId, day, page ?? 1, ct)
        );

        admin.MapPost(
            "/users",
            (
                HttpContext http,
                Demo.AdminAccountInput input,
                AcademicAccounts accounts,
                CancellationToken ct
            ) => accounts.AdminCreateAsync(http.AcademicActor().Id, input, ct)
        );

        admin.MapPost(
            "/users/{id:guid}/unlock",
            async (
                Guid id,
                HttpContext http,
                Demo.UnlockInput input,
                AcademicAccounts accounts,
                CancellationToken ct
            ) =>
            {
                await accounts.UnlockAsync(
                    http.AcademicActor().Id,
                    id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );

        admin.MapPost(
            "/users/{id:guid}/teacher-activation",
            async (
                Guid id,
                TeacherReissueInput input,
                IAcademicTeacherDecisions decisions,
                CancellationToken ct
            ) =>
            {
                await decisions.ReissueAcademicAsync(id, input, ct);
                return Results.NoContent();
            }
        );

        admin.MapPost(
            "/users/{id:guid}/suspension",
            async (
                Guid id,
                HttpContext http,
                Demo.SuspensionInput input,
                AcademicAdminCommands commands,
                CancellationToken ct
            ) =>
            {
                await commands.SuspendAsync(
                    http.AcademicActor().Id,
                    id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );

        admin.MapPost(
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

        admin.MapPost(
            "/users/{id:guid}/role",
            async (
                Guid id,
                HttpContext http,
                Demo.RoleInput input,
                AcademicAdminCommands commands,
                CancellationToken ct
            ) =>
            {
                if (!http.AcademicActor().Has(Permissions.AssignRoles))
                    return Results.Forbid();
                await commands.SetTeacherRoleAsync(
                    http.AcademicActor().Id,
                    id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );

        admin.MapPost(
            "/applications/{id:guid}",
            async (
                Guid id,
                HttpContext http,
                Demo.DecisionInput input,
                AcademicAdminCommands commands,
                CancellationToken ct
            ) =>
            {
                await commands.DecideAsync(
                    http.AcademicActor().Id,
                    id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );

        admin.MapPost(
            "/announcement",
            async (
                HttpContext http,
                Demo.AnnouncementInput input,
                AcademicAdminCommands commands,
                CancellationToken ct
            ) =>
            {
                await commands.PublishAnnouncementAsync(
                    http.AcademicActor().Id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );

        var materials = admin.MapGroup("/study-materials");

        materials.MapGet(
            "",
            (
                HttpContext http,
                AcademicMaterials service,
                CancellationToken ct
            ) => service.ListAsync(http.AcademicActor(), ct)
        );

        materials.MapGet(
            "/detail",
            (
                HttpContext http,
                string? id,
                AcademicMaterials service,
                CancellationToken ct
            ) => service.DetailAsync(http.AcademicActor(), id, ct)
        );

        materials.MapPost(
            "/draft",
            (
                HttpContext http,
                Demo.DraftInput input,
                AcademicMaterials service,
                CancellationToken ct
            ) => service.SaveDraftAsync(http.AcademicActor().Id, input, ct)
        );

        materials.MapPost(
            "/publish",
            (
                HttpContext http,
                Demo.StateInput input,
                AcademicMaterials service,
                CancellationToken ct
            ) =>
                service.SetPublicationAsync(
                    http.AcademicActor().Id,
                    input,
                    false,
                    ct
                )
        );

        materials.MapPost(
            "/archive",
            (
                HttpContext http,
                Demo.StateInput input,
                AcademicMaterials service,
                CancellationToken ct
            ) =>
                service.SetPublicationAsync(
                    http.AcademicActor().Id,
                    input,
                    true,
                    ct
                )
        );
    }
}
