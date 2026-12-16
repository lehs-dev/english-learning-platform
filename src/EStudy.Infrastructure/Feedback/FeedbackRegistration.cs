using EStudy.Application.Feedback;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Feedback;

internal static class FeedbackRegistration
{
    internal static IServiceCollection AddFeedback(
        this IServiceCollection services
    )
    {
        services.AddScoped<IFeedbackUnitOfWork, SqlFeedbackUnitOfWork>();
        services.AddScoped<IFeedbackIdentity, SqlFeedbackIdentity>();
        services.AddScoped<
            ICourseFeedbackRatingStore,
            SqlCourseFeedbackRatingStore
        >();
        services.AddScoped<IReportRepository, SqlReportRepository>();
        services.AddScoped<IFeedbackReportQueries, SqlFeedbackReportQueries>();
        services.AddScoped<
            IReportRemediationStore,
            SqlReportRemediationStore
        >();
        services.AddScoped<FeedbackAccess>();
        services.AddScoped<CourseFeedbackRatingService>();
        services.AddScoped<ReportIntakeService>();
        services.AddScoped<ReportRemediationService>();
        services.AddScoped<ReportModerationService>();
        return services;
    }
}
