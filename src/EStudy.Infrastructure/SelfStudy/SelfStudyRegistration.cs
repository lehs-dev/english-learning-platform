using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Infrastructure.Retention.Library;
using EStudy.Infrastructure.SelfStudy.Catalog;
using EStudy.Infrastructure.SelfStudy.Curricula;
using EStudy.Infrastructure.SelfStudy.Dashboard;
using EStudy.Infrastructure.SelfStudy.History;
using EStudy.Infrastructure.SelfStudy.Persistence;
using EStudy.Infrastructure.SelfStudy.Profiles;
using EStudy.Infrastructure.SelfStudy.Rewards;
using EStudy.Infrastructure.SelfStudy.Vocabulary;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.SelfStudy;

internal static class SelfStudyRegistration
{
    internal static IServiceCollection AddSelfStudy(
        this IServiceCollection services
    )
    {
        services.AddSingleton<EmbeddedStudyCatalog>();
        services.AddSingleton<EmbeddedMaterialCatalog>();
        services.AddScoped<VocabularyLibrary>();
        services.AddScoped<
            IVocabularyLibraryQueries,
            VocabularyLibraryService
        >();
        services.AddScoped<LearnerStudyProfileStore>();
        services.AddScoped<ILearnerStudyProfileStore>(provider =>
            provider.GetRequiredService<LearnerStudyProfileStore>()
        );
        services.AddScoped<ILearnerStudyPreferencePersistence>(provider =>
            provider.GetRequiredService<LearnerStudyProfileStore>()
        );
        services.AddScoped<LearnerStudyProfileService>();
        services.AddScoped<ILearnerStudyPreferences>(provider =>
            provider.GetRequiredService<LearnerStudyProfileService>()
        );
        services.AddScoped<IStudyAttendance>(provider =>
            provider.GetRequiredService<LearnerStudyProfileService>()
        );
        services.AddScoped<ILearnerAvatarStorage, LearnerAvatarStore>();
        services.AddScoped<IVocabularyWordSource>(provider =>
            provider.GetRequiredService<VocabularyLibrary>()
        );
        services.AddSingleton<IVocabularyActivityCatalog>(provider =>
            provider.GetRequiredService<EmbeddedStudyCatalog>()
        );
        services.AddScoped<
            IVocabularyBankPersistence,
            SqlVocabularyBankStore
        >();
        services.AddScoped<VocabularyBankQueries>();
        services.AddScoped<IVocabularyBankQueries>(provider =>
            provider.GetRequiredService<VocabularyBankQueries>()
        );
        services.AddScoped<IVocabularyBankCommands, VocabularyBankService>();
        services.AddScoped<VocabularyStudyActivityService>();
        services.AddScoped<CurriculumStudyQueries>();
        services.AddScoped<ICurriculumStudyQueries>(provider =>
            provider.GetRequiredService<CurriculumStudyQueries>()
        );
        services.AddScoped<StudySessionService>();
        services.AddScoped<IStudySessionStore, SqlStudySessionStore>();
        services.AddScoped<IStudyActivitySource, StudyActivitySource>();
        services.AddScoped<IStudyRewardLedger, SqlStudyRewardLedger>();
        services.AddScoped<
            IStudyCompletionRewards,
            StudyCompletionRewardService
        >();
        services.AddScoped<IStudyReviewCardSource, StudyReviewCardSource>();
        services.AddScoped<
            IStudyVocabularyReviews,
            StudyVocabularyReviewService
        >();
        services.AddScoped<
            IStudySessionTransactions,
            SqlStudySessionTransactions
        >();
        services.AddScoped<StudyHistoryQueries>();
        services.AddScoped<IStudyHistoryQueries>(provider =>
            provider.GetRequiredService<StudyHistoryQueries>()
        );
        services.AddScoped<IStudyDashboardReader, StudyDashboardReader>();
        services.AddScoped<StudyDashboardService>();
        return services;
    }
}
