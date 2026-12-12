internal static class ApiEndpoints
{
    internal static void MapApi(this WebApplication app, bool academicDemo)
    {
        app.MapOpenApi();
        app.MapHealthChecks("/health/live");

        var api = app.MapGroup("/api/v1");
        api.AddEndpointFilter(ApiFilters.ValidateCsrf);
        api.AddEndpointFilter(new TeacherWorkspaceFilter(academicDemo));

        if (academicDemo)
            api.MapAcademicDemo();

        AuthenticationEndpoints.Map(api);
        CatalogEndpoints.Map(api, academicDemo);
        ProfileEndpoints.Map(api);
        TeacherPartnershipEndpoints.Map(api);
        EnrollmentEndpoints.Map(api);
        SessionEndpoints.Map(api);
        ProgressEndpoints.Map(api);
        EngagementEndpoints.Map(api);
        CurriculumEndpoints.Map(api);
        VocabularyEndpoints.Map(api);
        StudioEndpoints.Map(api, academicDemo);
        GovernanceEndpoints.Map(api);
        TeacherProfileEndpoints.Map(api);
        TeacherGuidanceEndpoints.Map(api, includeAssignments: !academicDemo);
        CourseFeedbackEndpoints.Map(api);
        TeacherCourseScopeEndpoints.Map(api);
        TeacherAnalyticsEndpoints.Map(api);
        AdminAnalyticsEndpoints.Map(api);
        ScoringPolicyEndpoints.Map(api);
        MediaEndpoints.Map(api);
        CourseReviewEndpoints.Map(api);
    }
}
