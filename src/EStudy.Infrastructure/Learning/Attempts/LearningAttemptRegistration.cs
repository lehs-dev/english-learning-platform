using EStudy.Application.Learning.Attempts;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Learning.Attempts;

public static class LearningAttemptRegistration
{
    public static IServiceCollection AddLearningAttempts(
        this IServiceCollection services
    ) =>
        services
            .AddScoped<IAttemptStore, SqlAttemptStore>()
            .AddScoped<IAttemptLessons, SqlAttemptLessons>()
            .AddScoped<AttemptService>();
}
