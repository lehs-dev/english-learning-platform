using EStudy.Application.Identity;
using EStudy.Application.Identity.Access;
using EStudy.Infrastructure.Identity.Registration;
using EStudy.Infrastructure.Identity.Teachers.Recovery;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity.Access;

internal static class IdentityAccessRegistration
{
    internal static IServiceCollection AddIdentityAccessServices(
        this IServiceCollection services
    )
    {
        services.AddScoped<IIdentityAccountFacts, SqlIdentityAccountFacts>();
        services.AddScoped<
            IIdentitySessionCredentials,
            IdentitySessionCredentials
        >();
        services.AddScoped<TeacherCredentialAccess>();
        services.AddScoped<IIdentityAccess, IdentityAccessService>();
        services.AddSingleton<IIdentityTokenCodec, IdentityTokenCodec>();
        services.AddSingleton<
            IRecoveryAttemptLimiter,
            PasswordRecoveryThrottle
        >();
        services.AddScoped<
            IRegistrationCredentials,
            IdentityRegistrationCredentials
        >();
        services.AddScoped<IRegistrationAccounts, SqlRegistrationAccounts>();
        services.AddScoped<IRegistrationAccess, LearnerRegistrationService>();
        services.AddScoped<
            IPasswordResetCredentials,
            IdentityPasswordResetCredentials
        >();
        services.AddScoped<IPasswordRecoveryAccess, PasswordResetService>();
        services.AddScoped<
            ITeacherRecoveryCredentials,
            IdentityTeacherRecoveryCredentials
        >();
        services.AddScoped<TeacherRecoverySetupService>();
        return services;
    }
}
