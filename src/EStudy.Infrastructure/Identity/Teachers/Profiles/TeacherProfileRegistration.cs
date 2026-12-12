using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Configuration;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using EStudy.Infrastructure.SelfStudy.Profiles;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity;

internal static class TeacherProfileRegistration
{
    internal static IServiceCollection AddTeacherProfiles(
        this IServiceCollection services
    )
    {
        services.AddScoped<TeacherProfileSql>();
        services.AddScoped<
            ITeacherProfileRepository,
            SqlTeacherProfileRepository
        >();
        services.AddScoped<ITeacherProfileQueries, SqlTeacherProfileQueries>();
        services.AddScoped<
            ITeacherProfileUnitOfWork,
            SqlTeacherProfileUnitOfWork
        >();
        services.AddScoped<
            ITeacherProfileIdentity,
            SqlTeacherProfileIdentity
        >();
        services.AddScoped<ITeacherProfileAvatars, SqlTeacherProfileAvatars>();
        services.AddScoped<TeacherProfileAccess>();
        services.AddScoped<TeacherProfileEditorService>();
        services.AddScoped<TeacherProfileReviewService>();
        services.AddScoped<TeacherProfileAvatarService>();
        services.AddScoped<TeacherProfileDirectoryService>();
        services.AddScoped<TeacherPublicProfileService>();
        return services;
    }
}
