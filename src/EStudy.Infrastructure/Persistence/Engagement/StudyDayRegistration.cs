using EStudy.Application.Engagement;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Persistence;

internal static class StudyDayRegistration
{
    internal static IServiceCollection AddStudyDays(
        this IServiceCollection services
    )
    {
        services.AddScoped<IStudyDayPersistence, SqlStudyDayPersistence>();
        services.AddScoped<IStudyDayTransactions, SqlStudyDayTransactions>();
        services.AddScoped<StudyDayService>();
        services.AddScoped<IStudyDayQueries>(provider =>
            provider.GetRequiredService<StudyDayService>()
        );
        services.AddScoped<IStudyDayStaging>(provider =>
            provider.GetRequiredService<StudyDayService>()
        );
        services.AddScoped<IStudyDayCheckIn>(provider =>
            provider.GetRequiredService<StudyDayService>()
        );
        services.AddScoped<IStudyActivityCommit>(provider =>
            provider.GetRequiredService<StudyDayService>()
        );
        services.AddScoped<IStudyPreferenceCommit>(provider =>
            provider.GetRequiredService<StudyDayService>()
        );
        services.AddScoped<StudyDayCheckInService>();
        return services;
    }
}
