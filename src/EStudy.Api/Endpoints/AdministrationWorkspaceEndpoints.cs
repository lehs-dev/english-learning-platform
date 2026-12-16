using EStudy.Application.Analytics.Administration;
using EStudy.Application.Content.Materials;
using EStudy.Application.Identity;
using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Administration;
using EStudy.Application.Identity.TeacherApplications;
using EStudy.Application.Site;

internal static class AdministrationWorkspaceEndpoints
{
    internal static void Map(RouteGroupBuilder admin)
    {
        admin.MapGet(
            "",
            (
                HttpContext http,
                AdminDashboardService dashboard,
                CancellationToken ct
            ) => dashboard.ReadAsync(http.WorkspaceActor(), ct)
        );

        AdministrationReportEndpoints.Map(admin);

        admin.MapPost(
            "/users",
            (
                HttpContext http,
                CreateAdminAccountRequest input,
                IAccountAdministration accounts,
                CancellationToken ct
            ) => accounts.AdminCreateAsync(http.WorkspaceActor().Id, input, ct)
        );

        admin.MapPost(
            "/users/{id:guid}/unlock",
            async (
                Guid id,
                HttpContext http,
                UnlockAccountRequest input,
                IAccountAdministration accounts,
                CancellationToken ct
            ) =>
            {
                await accounts.UnlockAsync(
                    http.WorkspaceActor().Id,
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
                IPortalTeacherDecisions decisions,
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
                ChangeAccountSuspensionRequest input,
                IAccountGovernance commands,
                CancellationToken ct
            ) =>
            {
                await commands.SuspendAsync(
                    http.WorkspaceActor().Id,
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
                ChangeDisplayNameRequest input,
                IAccountProfile accounts,
                CancellationToken ct
            ) =>
            {
                await accounts.RenameAsync(http.WorkspaceActor().Id, input, ct);
                return Results.NoContent();
            }
        );

        admin.MapPost(
            "/users/{id:guid}/role",
            async (
                Guid id,
                HttpContext http,
                ChangeCourseCreationPermissionRequest input,
                IAccountGovernance commands,
                CancellationToken ct
            ) =>
            {
                if (!http.WorkspaceActor().Has(Permissions.AssignRoles))
                    return Results.Forbid();
                await commands.SetTeacherRoleAsync(
                    http.WorkspaceActor().Id,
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
                DecideTeacherApplicationRequest input,
                ITeacherApplicationReview commands,
                CancellationToken ct
            ) =>
            {
                await commands.DecideAsync(
                    http.WorkspaceActor().Id,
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
                UpdateSiteAnnouncementRequest input,
                ISiteAnnouncements commands,
                CancellationToken ct
            ) =>
            {
                await commands.PublishAnnouncementAsync(
                    http.WorkspaceActor().Id,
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
                StudyMaterialQueryService service,
                CancellationToken ct
            ) => service.ListAsync(http.WorkspaceActor(), ct)
        );

        materials.MapGet(
            "/detail",
            (
                HttpContext http,
                string? id,
                StudyMaterialQueryService service,
                CancellationToken ct
            ) => service.DetailAsync(http.WorkspaceActor(), id, ct)
        );

        materials.MapPost(
            "/draft",
            (
                HttpContext http,
                SaveStudyMaterialRequest input,
                IStudyMaterialCommands service,
                CancellationToken ct
            ) => service.SaveDraftAsync(http.WorkspaceActor().Id, input, ct)
        );

        materials.MapPost(
            "/publish",
            (
                HttpContext http,
                ChangeStudyMaterialStateRequest input,
                IStudyMaterialCommands service,
                CancellationToken ct
            ) =>
                service.SetPublicationAsync(
                    http.WorkspaceActor().Id,
                    input,
                    false,
                    ct
                )
        );

        materials.MapPost(
            "/archive",
            (
                HttpContext http,
                ChangeStudyMaterialStateRequest input,
                IStudyMaterialCommands service,
                CancellationToken ct
            ) =>
                service.SetPublicationAsync(
                    http.WorkspaceActor().Id,
                    input,
                    true,
                    ct
                )
        );
    }
}
