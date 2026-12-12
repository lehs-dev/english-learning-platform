using EStudy.Application.Analytics;
using EStudy.Application.Analytics.Administration;
using EStudy.Application.Analytics.Teaching;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Content.Authoring;
using EStudy.Application.Content.EditorialReview;
using EStudy.Application.Content.Materials;
using EStudy.Application.Content.QuestionBank;
using EStudy.Application.Discussions;
using EStudy.Application.Engagement;
using EStudy.Application.Feedback;
using EStudy.Application.Identity;
using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Administration;
using EStudy.Application.Identity.TeacherApplications;
using EStudy.Application.Learning;
using EStudy.Application.Media;
using EStudy.Application.Retention;
using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Application.Site;
using EStudy.Application.Speech;
using EStudy.Infrastructure.Analytics.Administration;
using EStudy.Infrastructure.Analytics.Teaching;
using EStudy.Infrastructure.Configuration;
using EStudy.Infrastructure.Content;
using EStudy.Infrastructure.Content.Authoring;
using EStudy.Infrastructure.Content.EditorialReview;
using EStudy.Infrastructure.Content.Materials;
using EStudy.Infrastructure.Content.QuestionBank;
using EStudy.Infrastructure.Development;
using EStudy.Infrastructure.Development.Seeding;
using EStudy.Infrastructure.Discussions;
using EStudy.Infrastructure.Feedback;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Identity.Access;
using EStudy.Infrastructure.Identity.Accounts;
using EStudy.Infrastructure.Identity.Administration;
using EStudy.Infrastructure.Identity.Authorization.Mutations;
using EStudy.Infrastructure.Identity.Authorization.Queries;
using EStudy.Infrastructure.Identity.Teachers.Partnership;
using EStudy.Infrastructure.Learning;
using EStudy.Infrastructure.Media;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using EStudy.Infrastructure.Retention.Library;
using EStudy.Infrastructure.SelfStudy;
using EStudy.Infrastructure.SelfStudy.Catalog;
using EStudy.Infrastructure.SelfStudy.Curricula;
using EStudy.Infrastructure.SelfStudy.Dashboard;
using EStudy.Infrastructure.SelfStudy.History;
using EStudy.Infrastructure.SelfStudy.Profiles;
using EStudy.Infrastructure.SelfStudy.Vocabulary;
using EStudy.Infrastructure.Site;
using EStudy.Infrastructure.Speech;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config,
        IHostEnvironment environment
    )
    {
        var connection = config.GetConnectionString("StudyDb")
            ?? throw new InvalidOperationException(
                "Configure ConnectionStrings:StudyDb."
            );
        services.AddDbContext<StudyDbContext>(o => o.UseSqlServer(connection));
        services.AddScoped<IUnitOfWork, StudyUnitOfWork>();
        services.AddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddSingleton(
            ApplicationRuntimeOptions.Read(config, environment)
        );
        services.AddScoped<
            ITrialAccountProvider,
            DevelopmentTrialAccountProvider
        >();
        services.AddScoped<StudyFixtureSeed>();
        services.AddScoped<DemoVocabularyLibrarySeed>();
        services.AddScoped<LegacyVocabularyBankImport>();

        var keys = DataProtectionDirectory.Open(config, environment);
        services
            .AddDataProtection()
            .SetApplicationName("EStudy.V3")
            .PersistKeysToFileSystem(keys);
        services.AddSingleton(LeaderboardAliases.Load(keys));

        AddAccounts(services, config, environment);
        AddGovernance(services);
        AddTeachers(services);
        AddCourses(services);
        AddLearning(services);
        AddEngagement(services);
        AddVocabulary(services);
        AddFeatureAdapters(services);
        return services;
    }

    private static void AddAccounts(
        IServiceCollection services,
        IConfiguration config,
        IHostEnvironment environment
    )
    {
        services
            .AddIdentity<IdentityUser<Guid>, IdentityRole<Guid>>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireUppercase = true;
                o.Password.RequireLowercase = true;
                o.Password.RequireDigit = true;
                o.Password.RequireNonAlphanumeric = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.SignIn.RequireConfirmedEmail = true;
                o.Tokens.PasswordResetTokenProvider =
                    PasswordResetTokenProvider.ProviderName;
            })
            .AddEntityFrameworkStores<StudyDbContext>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<PasswordResetTokenProvider>(
                PasswordResetTokenProvider.ProviderName
            )
            .AddSignInManager<AccountKindSignInManager>();
        services.RemoveAll<IUserValidator<IdentityUser<Guid>>>();
        services.AddScoped<
            IUserValidator<IdentityUser<Guid>>,
            AccountKindUserValidator
        >();

        services.AddSingleton(_ => SmtpSettings.Read(config, environment));
        services.Configure<DataProtectionTokenProviderOptions>(o =>
            o.TokenLifespan = TimeSpan.FromHours(24)
        );
        services.AddIdentityAccessServices();
        services.AddScoped<SmtpConfirmationDelivery>();
        services.AddScoped<IConfirmationDelivery>(s =>
            s.GetRequiredService<SmtpConfirmationDelivery>()
        );
        services.AddScoped<IPasswordRecoveryDelivery>(s =>
            s.GetRequiredService<SmtpConfirmationDelivery>()
        );
        services.AddScoped<ITeacherRecoveryDelivery>(s =>
            s.GetRequiredService<SmtpConfirmationDelivery>()
        );
        services.AddScoped<PasswordRecoveryService>();
        services.AddScoped<RegistrationService>();
    }

    private static void AddGovernance(IServiceCollection services)
    {
        services.AddScoped<MfaSessionContext>();
        services.AddScoped<IGovernanceProofSource, AdminMfaProofSource>();
        services.AddScoped<
            IGovernanceAuthorityStore,
            SqlGovernanceAuthorityStore
        >();
        services.AddScoped<AccountGovernanceAuthority>();
        services.AddEngagementModeration();
        services.AddGovernanceMutations();
        services.AddAccountGovernanceQueries();
        services.AddScoped<IAuthorizationContext, SqlAuthorizationContext>();
        services.AddScoped<IGovernedAdminRead, GovernedAdminReadService>();
        services.AddScoped<
            IContentSessionIdentity,
            ContentSessionIdentitySource
        >();
        services.AddScoped<IAdminMfaIdentityContext, IdentityAdminMfaContext>();
        services.AddScoped<IAdminMfaStateStore, SqlAdminMfaStateStore>();
        services.AddScoped<
            IAdminMfaSecretProvider,
            DataProtectedAdminMfaSecrets
        >();
        services.AddScoped<IAdminMfa, AdminMfaService>();
        services.AddScoped<
            IPrivilegedContentTransaction,
            PrivilegedContentTransactionService
        >();
        services.AddScoped<IRoleInventory, RoleInventory>();
        services.AddScoped<RoleInventoryService>();
        services.AddScoped<IAdminAnalytics, AdminAnalyticsService>();
        services.AddScoped<IAdminAnalyticsQueries, SqlAdminAnalyticsQueries>();
    }

    private static void AddTeachers(IServiceCollection services)
    {
        services.AddScoped<ITeacherApplicationStore, TeacherApplicationStore>();
        services.AddTeacherProfiles();
        services.AddTeacherPartnership();
        services.AddScoped<TeacherRecoveryService>();
        services.AddScoped<TeacherApplicationService>();
        services.AddScoped<
            ITeacherCourseScopeStore,
            SqlTeacherCourseScopeStore
        >();
        services.AddScoped<SqlTeacherIdentityFacts>();
        services.AddScoped<ITeacherCourseScopeIdentity>(provider =>
            provider.GetRequiredService<SqlTeacherIdentityFacts>()
        );
        services.AddScoped<ITeacherSessionIdentity>(provider =>
            provider.GetRequiredService<SqlTeacherIdentityFacts>()
        );
        services.AddScoped<
            ITeacherCourseScopeUnitOfWork,
            SqlTeacherCourseScopeUnitOfWork
        >();
        services.AddScoped<TeacherCourseScopeService>();
        services.AddScoped<ITeacherAnalyticsStore, SqlTeacherAnalyticsStore>();
        services.AddScoped<
            ITeacherAnalyticsUnitOfWork,
            SqlTeacherAnalyticsUnitOfWork
        >();
        services.AddScoped<TeacherAnalyticsService>();
        services.AddTeacherGuidance();
    }

    private static void AddCourses(IServiceCollection services)
    {
        services.AddScoped<ICourseRepository, CourseStore>();
        services.AddScoped<
            IEditorialReviewAuditWriter,
            EditorialReviewAuditWriter
        >();
        services.AddScoped<ICourseOrderCommit, CourseOrderCommit>();
        services.AddScoped<IStudioCourseQueries, StudioCourseQueries>();
        services.AddScoped<CourseCatalogStore>();
        services.AddScoped<ICourseCatalogReader>(sp =>
            sp.GetRequiredService<CourseCatalogStore>()
        );
        services.AddScoped<CourseCatalogService>();

        services.AddScoped<CoursePublicationStore>();
        services.AddScoped<ICoursePublications>(s =>
            s.GetRequiredService<CoursePublicationStore>()
        );
        services.AddScoped<CourseVersionAccessStore>();
        services.AddScoped<ICourseVersionAccess>(s =>
            s.GetRequiredService<CourseVersionAccessStore>()
        );
        services.AddScoped<ICourseTakedownStore>(s =>
            s.GetRequiredService<CourseVersionAccessStore>()
        );
        services.AddScoped<CourseVersionAccess>();
        services.AddScoped<CourseAvailabilityService>();
        services.AddScoped<IScoringPolicyStore, SqlScoringPolicyStore>();
        services.AddScoped<ScoringPolicyService>();
        services.AddStudyMedia();
        services.AddScoped<IDraftPreviewReader, DraftPreviewReader>();
        services.AddScoped<DraftPreviewService>();
        services.AddScoped<
            IEditorialReviewQueries,
            EditorialReviewQueryStore
        >();
        services.AddScoped<EditorialReviewService>();

        services.AddScoped<CourseRatingStore>();
        services.AddScoped<ICourseRatingEligibility>(s =>
            s.GetRequiredService<CourseRatingStore>()
        );
        services.AddScoped<ICourseRatingRepository>(s =>
            s.GetRequiredService<CourseRatingStore>()
        );
        services.AddScoped<CourseRatingService>();
        services.AddFeedback();
    }

    private static void AddLearning(IServiceCollection services)
    {
        services.AddScoped<EnrollmentStore>();
        services.AddScoped<IEnrollmentRepository>(s =>
            s.GetRequiredService<EnrollmentStore>()
        );
        services.AddScoped<IEnrollmentQueries>(s =>
            s.GetRequiredService<EnrollmentStore>()
        );
        services.AddScoped<EnrollmentService>();
        services.AddScoped<ILearningProfileRepository, LearningProfileStore>();
        services.AddScoped<LearnerOnboardingService>();
        services.AddScoped<LearningProfileService>();

        services.AddScoped<SessionStore>();
        services.AddScoped<ISessionRepository>(s =>
            s.GetRequiredService<SessionStore>()
        );
        services.AddScoped<ISessionQueries>(s =>
            s.GetRequiredService<SessionStore>()
        );
        services.AddCourseSessions();
        services.AddScoped<ILessonCompletionStore, SqlLessonCompletionStore>();
        services.AddScoped<LessonCompletionService>();

        services.AddScoped<ProgressStore>();
        services.AddScoped<IProgressQueries>(s =>
            s.GetRequiredService<ProgressStore>()
        );
        services.AddScoped<ILearnerHomeQueries>(s =>
            s.GetRequiredService<ProgressStore>()
        );
        services.AddScoped<ProgressService>();
        services.AddScoped<LearnerHomeService>();
        services.AddScoped<SqlCurriculumStore>();
        services.AddScoped<ICurriculumQueries>(s =>
            s.GetRequiredService<SqlCurriculumStore>()
        );
        services.AddScoped<ICurriculumSelections>(s =>
            s.GetRequiredService<SqlCurriculumStore>()
        );
        services.AddScoped<CurriculumService>();
    }

    private static void AddEngagement(IServiceCollection services)
    {
        services.AddStudyDays();
        services.AddDailyPlanning();
        services.AddSingleton<ITimeZoneCatalogue, IanaTimeZoneCatalogue>();
        services.AddScoped<ILeaderboardQueries, SqlLeaderboardQueries>();
        services.AddScoped<LeaderboardService>();
    }

    private static void AddVocabulary(IServiceCollection services)
    {
        services.AddScoped<VocabularyStore>();
        services.AddScoped<IVocabularyRepository>(s =>
            s.GetRequiredService<VocabularyStore>()
        );
        services.AddScoped<IVocabularyQueries>(s =>
            s.GetRequiredService<VocabularyStore>()
        );
        services.AddScoped<IVocabularyUnitOfWork>(s =>
            s.GetRequiredService<VocabularyStore>()
        );
        services.AddScoped<VocabularyService>();
        services.AddScoped<
            IVocabularyCollectionQueries,
            SqlVocabularyCollections
        >();
        services.AddScoped<VocabularyCollectionService>();
        services.AddVocabularyReviews();
        services.AddScoped<IDictionaryCatalogue, SqlDictionaryCatalogue>();
        services.AddScoped<DictionaryService>();
    }

    private static void AddFeatureAdapters(IServiceCollection services)
    {
        services.AddDiscussions();
        services.AddAccountAdministration();
        services.AddContentAuthoring();
        services.AddSingleton<EmbeddedStudyCatalog>();
        services.AddSingleton<EmbeddedMaterialCatalog>();
        services.AddScoped<VocabularyLibrary>();
        services.AddAccountServices();
        services.AddSelfStudy();
        services.AddScoped<SiteQueries>();
        services.AddScoped<TeacherDashboardQueries>();
        services.AddScoped<AdminDashboardQueries>();
        services.AddScoped<AdminReportingQueries>();
        services.AddScoped<LocalSpeechSynthesizer>();
        services.AddScoped<IAdministrationQueries>(services =>
            services.GetRequiredService<AdminDashboardQueries>()
        );
        services.AddScoped<IAdministrationReports>(services =>
            services.GetRequiredService<AdminReportingQueries>()
        );
        services.AddScoped<ITeacherReportingQueries>(services =>
            services.GetRequiredService<TeacherDashboardQueries>()
        );
        services.AddScoped<ISiteQueries>(services =>
            services.GetRequiredService<SiteQueries>()
        );
        services.AddScoped<
            IVocabularyLibraryQueries,
            VocabularyLibraryService
        >();
        services.AddScoped<ILearnerAvatarStorage>(services =>
            services.GetRequiredService<LearnerAvatarStore>()
        );
        services.AddScoped<ICurriculumStudyQueries>(services =>
            services.GetRequiredService<CurriculumStudyQueries>()
        );
        services.AddScoped<IStudyDashboardQuery>(services =>
            services.GetRequiredService<StudyDashboardQuery>()
        );
        services.AddScoped<IStudyHistoryQueries>(services =>
            services.GetRequiredService<StudyHistoryQueries>()
        );
        services.AddScoped<ISpeechSynthesizer>(services =>
            services.GetRequiredService<LocalSpeechSynthesizer>()
        );
    }
}
