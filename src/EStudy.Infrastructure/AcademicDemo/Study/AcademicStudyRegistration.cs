using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.AcademicDemo;

internal static class AcademicStudyRegistration
{
    internal static IServiceCollection AddAcademicStudy(
        this IServiceCollection services
    )
    {
        services.AddScoped<StudyProfiles>();
        services.AddScoped<StudyAvatars>();
        services.AddScoped<StudyBank>();
        services.AddScoped<StudyCurriculum>();
        services.AddScoped<StudySessions>();
        services.AddScoped<StudyHistory>();
        services.AddScoped<StudyDashboard>();
        services.AddScoped<StudyFixtures>();
        return services;
    }
}
