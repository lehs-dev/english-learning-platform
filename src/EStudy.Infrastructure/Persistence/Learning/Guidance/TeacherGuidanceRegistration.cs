using EStudy.Application.Learning;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Persistence;

internal static class TeacherGuidanceRegistration
{
    internal static IServiceCollection AddTeacherGuidance(
        this IServiceCollection services
    )
    {
        services.AddScoped<TeacherGuidanceSql>();
        services.AddScoped<ITeacherOfferingStore, SqlTeacherOfferingStore>();
        services.AddScoped<
            IGuidedRelationshipStore,
            SqlGuidedRelationshipStore
        >();
        services.AddScoped<
            ITeacherAssignmentStore,
            SqlTeacherAssignmentStore
        >();
        services.AddScoped<
            ITeacherGuidanceIdentity,
            SqlTeacherGuidanceIdentity
        >();
        services.AddScoped<
            ITeacherGuidanceUnitOfWork,
            SqlTeacherGuidanceUnitOfWork
        >();
        services.AddScoped<TeacherGuidanceAccess>();
        services.AddScoped<TeacherOfferingService>();
        services.AddScoped<GuidedRelationshipService>();
        services.AddScoped<TeacherAssignmentService>();
        services.AddScoped<TeacherGuidanceService>();
        return services;
    }
}
