using EStudy.Application.Learning;

internal static class TeacherGuidanceEndpoints
{
    internal static void Map(RouteGroupBuilder api, bool includeAssignments)
    {
        var publicGroup = api.MapGroup("/catalog/teachers").NoStore();

        publicGroup.MapGet(
            "/{id:guid}/offerings",
            (
                Guid id,
                int? page,
                TeacherGuidanceService service,
                CancellationToken ct
            ) => service.PublicOfferingsAsync(id, page ?? 1, ct)
        );

        var teacher = api.MapGroup("/teacher/guidance")
            .RequireAuthorization()
            .NoStore();

        teacher.MapGet(
            "/offerings",
            (int? page, TeacherGuidanceService service, CancellationToken ct) =>
                service.OwnOfferingsAsync(page ?? 1, ct)
        );

        teacher.MapPost(
            "/offerings",
            (
                OfferingInput input,
                TeacherGuidanceService service,
                CancellationToken ct
            ) => service.SaveOfferingAsync(null, input, ct)
        );

        teacher.MapPost(
            "/offerings/{id:guid}",
            (
                Guid id,
                OfferingInput input,
                TeacherGuidanceService service,
                CancellationToken ct
            ) => service.SaveOfferingAsync(id, input, ct)
        );

        teacher.MapGet(
            "/relationships",
            (int? page, TeacherGuidanceService service, CancellationToken ct) =>
                service.TeacherRelationshipsAsync(page ?? 1, ct)
        );

        teacher.MapGet(
            "/relationships/{id:guid}/progress",
            (
                Guid id,
                int? page,
                TeacherGuidanceService service,
                CancellationToken ct
            ) => service.TeacherProgressAsync(id, page ?? 1, ct)
        );

        teacher.MapPost(
            "/relationships/{id:guid}/end",
            (
                Guid id,
                GuidedEndInput input,
                TeacherGuidanceService service,
                CancellationToken ct
            ) => service.EndAsync(id, input, true, ct)
        );

        var learner = api.MapGroup("/guided").RequireAuthorization().NoStore();

        learner.MapPost(
            "/offerings/{id:guid}/join",
            (
                Guid id,
                GuidedJoinInput input,
                TeacherGuidanceService service,
                CancellationToken ct
            ) => service.JoinAsync(id, input, ct)
        );

        learner.MapGet(
            "/relationships/{id:guid}/transfer-options",
            (
                Guid id,
                int? page,
                TeacherGuidanceService service,
                CancellationToken ct
            ) => service.TransferChoicesAsync(id, page ?? 1, ct)
        );

        learner.MapGet(
            "/relationships",
            (int? page, TeacherGuidanceService service, CancellationToken ct) =>
                service.LearnerRelationshipsAsync(page ?? 1, ct)
        );

        learner.MapPost(
            "/relationships/{id:guid}/end",
            (
                Guid id,
                GuidedEndInput input,
                TeacherGuidanceService service,
                CancellationToken ct
            ) => service.EndAsync(id, input, false, ct)
        );

        if (includeAssignments)
        {
            if (OpenApiGeneration.IsActive)
            {
                teacher = teacher.MapGroup("").WithGroupName("standard");
                learner = learner.MapGroup("").WithGroupName("standard");
            }
            teacher.MapGet(
                "/relationships/{id:guid}/assignments",
                (
                    Guid id,
                    int? page,
                    TeacherGuidanceService service,
                    CancellationToken ct
                ) => service.AssignmentsAsync(id, page ?? 1, true, ct)
            );

            teacher.MapPost(
                "/relationships/{id:guid}/assignments",
                (
                    Guid id,
                    AssignmentInput input,
                    TeacherGuidanceService service,
                    CancellationToken ct
                ) => service.AssignAsync(id, input, ct)
            );

            teacher.MapPost(
                "/relationships/{id:guid}/assignments/{assignmentId:guid}/cancel",
                (
                    Guid id,
                    Guid assignmentId,
                    AssignmentChangeInput input,
                    TeacherGuidanceService service,
                    CancellationToken ct
                ) =>
                    service.ChangeAssignmentAsync(
                        id,
                        assignmentId,
                        input,
                        false,
                        ct
                    )
            );

            teacher.MapPost(
                "/relationships/{id:guid}/assignments/{assignmentId:guid}/feedback",
                (
                    Guid id,
                    Guid assignmentId,
                    AssignmentChangeInput input,
                    TeacherGuidanceService service,
                    CancellationToken ct
                ) =>
                    service.ChangeAssignmentAsync(
                        id,
                        assignmentId,
                        input,
                        true,
                        ct
                    )
            );

            learner.MapGet(
                "/relationships/{id:guid}/assignments",
                (
                    Guid id,
                    int? page,
                    TeacherGuidanceService service,
                    CancellationToken ct
                ) => service.AssignmentsAsync(id, page ?? 1, false, ct)
            );
        }
    }
}
