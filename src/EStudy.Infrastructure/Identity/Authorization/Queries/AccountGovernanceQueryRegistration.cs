using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity.Authorization.Queries;

internal static class AccountGovernanceQueryRegistration
{
    internal static IServiceCollection AddAccountGovernanceQueries(
        this IServiceCollection services
    )
    {
        services.AddScoped<IGovernanceRoleReader, SqlGovernanceRoleReader>();
        services.AddScoped<
            IGovernanceAccountReader,
            SqlGovernanceAccountReader
        >();
        services.AddScoped<IGovernanceAuditReader, SqlGovernanceAuditReader>();
        services.AddScoped<
            IAccountGovernanceQueries,
            AccountGovernanceQueryService
        >();
        return services;
    }
}
