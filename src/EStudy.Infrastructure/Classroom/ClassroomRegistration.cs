using EStudy.Application.Catalog;
using EStudy.Application.Classroom;
using EStudy.Infrastructure.Catalog;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Classroom;

public static class ClassroomRegistration
{
    public static IServiceCollection AddClassroomAndCatalog(
        this IServiceCollection services
    )
    {
        services.AddScoped<IClassroomStore, SqlClassroomStore>();
        services.AddScoped<ILessonCommentStore, SqlClassroomStore>();
        services.AddScoped<ILessonStore, SqlLessonStore>();
        services.AddScoped<ILearningPathStore, SqlLearningPathStore>();
        services.AddScoped<ICatalogStore, SqlCatalogStore>();
        services.AddScoped<ClassroomService>();
        services.AddScoped<IClassroomQueries, ClassroomQueries>();
        services.AddScoped<ClassroomDirectory>();
        services.AddScoped<LessonCommentService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<LessonService>();
        services.AddScoped<LearningPathService>();
        return services;
    }
}
