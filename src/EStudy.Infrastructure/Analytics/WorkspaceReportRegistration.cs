using EStudy.Application.Analytics.Administration;
using EStudy.Application.Analytics.Teaching;
using EStudy.Infrastructure.Analytics.Administration;
using EStudy.Infrastructure.Analytics.Teaching;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Analytics;

internal static class WorkspaceReportRegistration
{
    internal static IServiceCollection AddWorkspaceReports(
        this IServiceCollection services
    )
    {
        services.AddScoped<IAdminDashboardReader, AdminDashboardReader>();
        services.AddScoped<AdminDashboardService>();
        services.AddScoped<IAdminRecordReader, AdminRecordReader>();
        services.AddScoped<IAdminAuditReader, AdminAuditReader>();
        services.AddScoped<IAdminActivityReader, AdminActivityReader>();
        services.AddScoped<AdminActivityService>();
        services.AddScoped<ITeacherDashboardReader, TeacherDashboardReader>();
        services.AddScoped<TeacherDashboardService>();
        services.AddScoped<ITeacherReportReader, TeacherReportReader>();
        services.AddScoped<TeacherReportService>();
        return services;
    }
}
