using EStudy.Application.Learning;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Learning;

internal static class CourseSessionRegistration
{
    internal static IServiceCollection AddCourseSessions(
        this IServiceCollection services
    )
    {
        services.AddScoped<CourseSessionAccess>();
        services.AddScoped<CourseSessionStartService>();
        services.AddScoped<CourseSessionLifecycleService>();
        services.AddScoped<CourseSessionAnswerService>();
        services.AddScoped<CourseSessionAssistanceService>();
        services.AddScoped<CourseSessionCompletionService>();
        return services;
    }
}
