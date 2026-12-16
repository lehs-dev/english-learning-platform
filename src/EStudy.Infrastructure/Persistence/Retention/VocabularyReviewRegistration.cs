using EStudy.Application.Retention;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Persistence;

internal static class VocabularyReviewRegistration
{
    internal static IServiceCollection AddVocabularyReviews(
        this IServiceCollection services
    )
    {
        services.AddScoped<SqlVocabularyReviewStore>();
        services.AddScoped<IVocabularyReviewStore>(provider =>
            provider.GetRequiredService<SqlVocabularyReviewStore>()
        );
        services.AddScoped<IVocabularyReviewQueries>(provider =>
            provider.GetRequiredService<SqlVocabularyReviewStore>()
        );
        services.AddScoped<IVocabularyReviewPersistence>(provider =>
            provider.GetRequiredService<SqlVocabularyReviewStore>()
        );
        services.AddScoped<VocabularyReviewCommitService>();
        services.AddScoped<VocabularyReviewService>();
        return services;
    }
}
