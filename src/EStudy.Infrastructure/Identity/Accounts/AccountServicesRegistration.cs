using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Authentication;
using EStudy.Application.Identity.Accounts.Profiles;
using EStudy.Application.Identity.Accounts.Provisioning;
using EStudy.Application.Identity.Accounts.Registration;
using EStudy.Infrastructure.Identity.Accounts.Authentication;
using EStudy.Infrastructure.Identity.Accounts.Profiles;
using EStudy.Infrastructure.Identity.Accounts.Provisioning;
using EStudy.Infrastructure.Identity.Accounts.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity.Accounts;

internal static class AccountServicesRegistration
{
    internal static IServiceCollection AddAccountServices(
        this IServiceCollection services
    )
    {
        services.AddScoped<IAccountUnitOfWork, SqlAccountUnitOfWork>();
        services.AddScoped<
            IAccountCreationStore,
            IdentityAccountCreationStore
        >();
        services.AddScoped<IAccountSignInStore, IdentityAccountSignInStore>();
        services.AddScoped<IAccountProfileStore, SqlAccountProfileStore>();
        services.AddScoped<
            IAccountProvisioningQueries,
            IdentityAccountProvisioningQueries
        >();
        services.AddScoped<IAccountLockoutStore, IdentityAccountLockoutStore>();
        services.AddScoped<
            IAccountAuthentication,
            AccountAuthenticationService
        >();
        services.AddScoped<IAccountProfile, AccountProfileService>();
        services.AddScoped<
            IAccountAdministration,
            AccountProvisioningService
        >();
        return services;
    }
}
