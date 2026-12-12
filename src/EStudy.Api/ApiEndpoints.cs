internal static class ApiEndpoints
{
    internal static void MapApi(this WebApplication app, bool localDemo)
    {
        app.MapOpenApi();
        app.MapHealthChecks("/health/live");

        var api = app.MapGroup("/api/v1");
        api.AddEndpointFilter(ApiFilters.ValidateCsrf);
        api.AddEndpointFilter(new TeacherWorkspaceFilter(localDemo));

        if (localDemo)
            api.MapLearningPlatform();

        AuthenticationEndpoints.Map(api);
        CatalogEndpoints.Map(api, localDemo);
        ProfileEndpoints.Map(api);
        TeacherPartnershipEndpoints.Map(api);
        EnrollmentEndpoints.Map(api);
        SessionEndpoints.Map(api);
        ProgressEndpoints.Map(api);
        EngagementEndpoints.Map(api);
        CurriculumEndpoints.Map(api);
        VocabularyEndpoints.Map(api);
        StudioEndpoints.Map(api, localDemo);
        GovernanceEndpoints.Map(api);
        TeacherProfileEndpoints.Map(api);
        TeacherGuidanceEndpoints.Map(api, includeAssignments: !localDemo);
        CourseFeedbackEndpoints.Map(api);
        TeacherCourseScopeEndpoints.Map(api);
        TeacherAnalyticsEndpoints.Map(api);
        AdminAnalyticsEndpoints.Map(api);
        ScoringPolicyEndpoints.Map(api);
        MediaEndpoints.Map(api);
        EditorialReviewEndpoints.Map(api);
    }
}
