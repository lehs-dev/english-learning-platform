using EStudy.Application.Identity;
using EStudy.Application.Identity.TeacherApplications;
using EStudy.Application.Identity.TeacherPartnership;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity.Teachers.Partnership;

internal static class TeacherPartnershipRegistration
{
    internal static IServiceCollection AddTeacherPartnership(
        this IServiceCollection services
    )
    {
        services.AddScoped<
            ITeacherPartnershipUnitOfWork,
            SqlTeacherPartnershipUnitOfWork
        >();
        services.AddScoped<
            ITeacherPartnershipIdentity,
            IdentityTeacherPartnershipContext
        >();
        services.AddScoped<
            ITeacherPartnershipAccounts,
            SqlTeacherPartnershipAccounts
        >();
        services.AddScoped<
            ITeacherApplicationDecisions,
            SqlTeacherApplicationDecisions
        >();
        services.AddScoped<
            ITeacherActivationGrants,
            SqlTeacherActivationGrants
        >();
        services.AddScoped<
            ITeacherRoleTemplateReader,
            SqlTeacherRoleTemplateReader
        >();
        services.AddScoped<TeacherPartnershipAccessService>();
        services.AddScoped<TeacherPartnershipAccountService>();
        services.AddScoped<TeacherPartnershipRoleService>();
        services.AddScoped<TeacherApplicationDecisionService>();
        services.AddScoped<TeacherActivationService>();
        services.AddScoped<
            IPortalTeacherDecisions,
            PortalTeacherDecisionService
        >();
        services.AddScoped<TeacherPartnershipService>();
        return services;
    }
}
