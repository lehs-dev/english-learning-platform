using EStudy.Application.Engagement;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Persistence;

internal static class DailyPlanningRegistration
{
    internal static IServiceCollection AddDailyPlanning(
        this IServiceCollection services
    )
    {
        services.AddScoped<IDailyPlanStore, SqlDailyPlanStore>();
        services.AddScoped<IDailyPlanQueries, DailyPlanQueries>();
        services.AddScoped<DailyPlanService>();
        return services;
    }
}
