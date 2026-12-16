using EStudy.Application.Analytics.Administration;

internal static class AdministrationReportEndpoints
{
    internal static void Map(RouteGroupBuilder admin)
    {
        var reports = admin
            .MapGroup("")
            .AddEndpointFilter(
                (context, next) =>
                {
                    AdminReportAccess.Require(
                        context.HttpContext.WorkspaceActor()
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
                IAdminRecordReader queries,
                CancellationToken ct
            ) =>
                queries.CoursesAsync(
                    new AdminCourseFilter(
                        q,
                        status,
                        start,
                        end,
                        sort,
                        page ?? 1
                    ),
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
                IAdminRecordReader queries,
                CancellationToken ct
            ) =>
                queries.EnrollmentsAsync(
                    new AdminEnrollmentFilter(
                        q,
                        status,
                        source,
                        start,
                        end,
                        sort,
                        page ?? 1
                    ),
                    ct
                )
        );

        reports.MapGet(
            "/analytics",
            (int? days, AdminActivityService service, CancellationToken ct) =>
                service.ReadAsync(days ?? 7, ct)
        );

        reports.MapGet(
            "/audit",
            (
                string? action,
                Guid? targetId,
                DateOnly? day,
                int? page,
                IAdminAuditReader audit,
                CancellationToken ct
            ) =>
                audit.ReadAsync(
                    new AdminAuditFilter(action, targetId, day, page ?? 1),
                    ct
                )
        );
    }
}
