using EStudy.Application.Engagement;
using EStudy.Infrastructure.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Persistence;

internal static class EngagementModerationRegistration
{
    internal static IServiceCollection AddEngagementModeration(
        this IServiceCollection services
    )
    {
        services.AddScoped<
            IEngagementModerationStore,
            SqlEngagementModerationStore
        >();
        services.AddScoped<
            IEngagementModerationIdentity,
            EngagementModerationIdentity
        >();
        services.AddScoped<EngagementModerationAccess>();
        services.AddScoped<IGovernedModeration, EngagementModerationService>();
        return services;
    }
}
