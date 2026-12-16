using EStudy.Application.Identity.Administration;
using EStudy.Application.Identity.TeacherApplications;
using EStudy.Application.Site;
using EStudy.Infrastructure.Site;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity.Administration;

internal static class AccountAdministrationRegistration
{
    internal static IServiceCollection AddAccountAdministration(
        this IServiceCollection services
    )
    {
        services.AddScoped<
            IAccountAdministrationStore,
            IdentityAccountAdministrationStore
        >();
        services.AddScoped<IAccountGovernance, AccountGovernanceService>();
        services.AddScoped<
            ITeacherApplicationReview,
            TeacherApplicationReviewService
        >();
        services.AddScoped<ISiteAnnouncementStore, SqlSiteAnnouncementStore>();
        services.AddScoped<ISiteAnnouncements, SiteAnnouncementService>();
        return services;
    }
}
