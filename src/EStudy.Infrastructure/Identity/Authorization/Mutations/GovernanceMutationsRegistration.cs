using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity.Authorization.Mutations;

internal static class GovernanceMutationsRegistration
{
    internal static IServiceCollection AddGovernanceMutations(
        this IServiceCollection services
    )
    {
        services.AddScoped<
            IGovernanceMutationUnitOfWork,
            SqlGovernanceMutationUnitOfWork
        >();
        services.AddScoped<IGovernanceRoleStore, SqlGovernanceRoleStore>();
        services.AddScoped<
            IGovernanceAccountStore,
            SqlGovernanceAccountStore
        >();
        services.AddScoped<GovernedSuspensionService>();
        services.AddScoped<
            IGovernanceMutations,
            AccountGovernanceMutationService
        >();
        return services;
    }
}
