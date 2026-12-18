internal static class ApiEndpoints
{
    internal static void MapApi(
        this WebApplication app,
        bool localDemo,
        bool platformRuntime
    )
    {
        app.MapOpenApi();
        app.MapHealthChecks("/health/live");

        var api = app.MapGroup("/api/v1");
        api.AddEndpointFilter(ApiFilters.ValidateCsrf);
        api.AddEndpointFilter(new TeacherWorkspaceFilter(localDemo));

        var v2 = app.MapGroup("/api/v2");
        v2.AddEndpointFilter(ApiFilters.ValidateCsrf);
        if (platformRuntime && !OpenApiGeneration.IsActive)
        {
            var v3 = app.MapGroup("/api/v3");
            v3.AddEndpointFilter(ApiFilters.ValidateCsrf);
            LearningEndpoints.Map(v3);
            V2IdentityEndpoints.Map(v2);
            V2DiscoveryEndpoints.Map(v2);
            V2PlanningEndpoints.Map(v2);
            V2AttemptEndpoints.Map(v2);
            V2StudioEndpoints.Map(v2);
            V2GoogleEndpoints.Map(v2);
            V2VocabularyEndpoints.Map(v2);
            V2UploadEndpoints.Map(v2);
            V2DiscussionEndpoints.Map(v2);
            V2EnrollmentEndpoints.Map(v2);
            V2InboxEndpoints.Map(v2);
            V2ManagementEndpoints.Map(v2);
            V2DictionaryEndpoints.Map(v2);
            V2FlashcardEndpoints.Map(v2);
            V2LibraryEndpoints.Map(v2);
        }

        if (!platformRuntime)
        {
            if (localDemo)
                (
                    OpenApiGeneration.IsActive
                        ? api.MapGroup("").WithGroupName("v1")
                        : api
                ).MapLearningPlatform();

            AuthenticationEndpoints.Map(api);
            CatalogEndpoints.Map(api);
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
            TeacherGuidanceEndpoints.Map(
                api,
                includeAssignments: !localDemo || OpenApiGeneration.IsActive
            );
            CourseFeedbackEndpoints.Map(api);
            TeacherCourseScopeEndpoints.Map(api);
            TeacherAnalyticsEndpoints.Map(api);
            AdminAnalyticsEndpoints.Map(api);
            ScoringPolicyEndpoints.Map(api);
            MediaEndpoints.Map(api);
            EditorialReviewEndpoints.Map(api);
        }
    }
}
