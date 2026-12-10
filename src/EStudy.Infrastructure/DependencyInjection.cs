using EStudy.Application.Analytics;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Application.Governance;
using EStudy.Application.Learning;
using EStudy.Application.Media;
using EStudy.Application.Retention;
using EStudy.Infrastructure.AcademicDemo;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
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
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config, IHostEnvironment environment)
    {
        // Placeholder allows EF design-time model creation; real DB commands require explicit configuration.
        var connection = config.GetConnectionString("StudyDb") ?? throw new InvalidOperationException("Configure ConnectionStrings:StudyDb.");
        services.AddDbContext<StudyDbContext>(o => o.UseSqlServer(connection));
        services.AddIdentity<IdentityUser<Guid>, IdentityRole<Guid>>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.Password.RequiredLength = 8;
            o.Password.RequireUppercase = true;
            o.Password.RequireLowercase = true;
            o.Password.RequireDigit = true;
            o.Password.RequireNonAlphanumeric = true;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            // Teacher username activation is a later use case; current email accounts must confirm.
            o.SignIn.RequireConfirmedEmail = true;
            o.Tokens.PasswordResetTokenProvider = PasswordResetTokenProvider.ProviderName;
        }).AddEntityFrameworkStores<StudyDbContext>().AddDefaultTokenProviders()
            .AddTokenProvider<PasswordResetTokenProvider>(PasswordResetTokenProvider.ProviderName)
            .AddSignInManager<AccountKindSignInManager>();
        services.RemoveAll<IUserValidator<IdentityUser<Guid>>>();
        services.AddScoped<IUserValidator<IdentityUser<Guid>>, AccountKindUserValidator>();
        // Stable across process restarts. Cloud must mount a durable, private directory.
        var keysPath = config["DataProtection:KeysPath"];
        if (string.IsNullOrWhiteSpace(keysPath))
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException("Configure DataProtection:KeysPath.");
            keysPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "EStudy", "DataProtectionKeys");
        }
        if (!Path.IsPathFullyQualified(keysPath))
            throw new InvalidOperationException("DataProtection:KeysPath must be an absolute path.");
        var directory = OperatingSystem.IsWindows()
            ? Directory.CreateDirectory(keysPath)
            : Directory.CreateDirectory(keysPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        // Do not chmod a directory supplied by the operator; reject an unsafe mount instead.
        if (!OperatingSystem.IsWindows() &&
            (File.GetUnixFileMode(directory.FullName) & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite |
                UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0)
            throw new InvalidOperationException("DataProtection:KeysPath must be private to the service account (mode 0700).");
        var probe = Path.Combine(directory.FullName, $".write-test-{Guid.NewGuid():N}");
        using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
        services.AddDataProtection().SetApplicationName("EStudy.V3").PersistKeysToFileSystem(directory);
        services.AddSingleton(_ => SmtpSettings.Read(config, environment));
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(24));
        services.AddScoped<IRegistrationAccess, RegistrationAccess>();
        services.AddScoped<SmtpConfirmationDelivery>();
        services.AddScoped<IConfirmationDelivery>(s => s.GetRequiredService<SmtpConfirmationDelivery>());
        services.AddScoped<IPasswordRecoveryDelivery>(s => s.GetRequiredService<SmtpConfirmationDelivery>());
        services.AddSingleton<PasswordRecoveryThrottle>();
        services.AddScoped<IPasswordRecoveryAccess, PasswordRecoveryAccess>();
        services.AddScoped<PasswordRecoveryUseCases>();
        services.AddScoped<RegistrationUseCases>();
        services.AddScoped<IIdentityAccess, IdentityAccess>();
        services.AddHttpContextAccessor();
        services.AddScoped<MfaSessionContext>();
        services.AddScoped<IGovernanceProofSource, AdminMfaProofSource>();
        services.AddScoped<GovernanceAuthority>();
        services.AddScoped<EngagementModerationAuthority>();
        services.AddScoped<IEngagementModerationAuthority>(s => s.GetRequiredService<EngagementModerationAuthority>());
        services.AddScoped<EngagementModerationStore>();
        services.AddScoped<IGovernedModeration, GovernedModeration>();
        services.AddScoped<GovernanceMutationStore>();
        services.AddScoped<IGovernanceMutations>(s => s.GetRequiredService<GovernanceMutationStore>());
        services.AddScoped<IGovernanceQueries, GovernanceQueries>();
        services.AddScoped<IGovernedAdminRead, GovernedAdminRead>();
        services.AddScoped<IAdminMfa, AdminMfaService>();
        services.AddScoped<IPrivilegedContentTransaction, LegacyContentMutationBoundary>();
        services.AddScoped<IRoleInventory, RoleInventory>();
        services.AddScoped<RoleInventoryUseCases>();
        services.AddScoped<ITeacherApplicationStore, TeacherApplicationStore>();
        services.AddScoped<ITeacherPublicProfiles, TeacherPublicProfileStore>();
        services.AddScoped<TeacherPublicProfileUseCases>();
        services.AddScoped<TeacherPartnershipStore>();
        services.AddScoped<ITeacherPartnershipStore>(sp => sp.GetRequiredService<TeacherPartnershipStore>());
        services.AddScoped<IAcademicTeacherDecisions>(sp => sp.GetRequiredService<TeacherPartnershipStore>());
        services.AddScoped<TeacherPartnershipUseCases>();
        services.AddScoped<ITeacherRecoveryStore, TeacherRecoveryStore>();
        services.AddScoped<ITeacherRecoveryDelivery>(s => s.GetRequiredService<SmtpConfirmationDelivery>());
        services.AddScoped<TeacherRecoveryUseCases>();
        services.AddScoped<TeacherApplicationUseCases>();
        services.AddScoped<CourseStore>();
        services.AddScoped<ICourseRepository>(s => s.GetRequiredService<CourseStore>());
        services.AddScoped<CoursePublicationStore>();
        services.AddScoped<ICoursePublications>(s => s.GetRequiredService<CoursePublicationStore>());
        services.AddScoped<CourseVersionAccessStore>();
        services.AddScoped<ICourseVersionAccess>(s => s.GetRequiredService<CourseVersionAccessStore>());
        services.AddScoped<ICourseTakedownStore>(s => s.GetRequiredService<CourseVersionAccessStore>());
        services.AddScoped<CourseVersionAccess>();
        services.AddScoped<CourseTakedownUseCases>();
        services.AddScoped<ICourseQueries>(s => s.GetRequiredService<CourseStore>());
        services.AddScoped<ICourseReviewAuditWriter>(s => s.GetRequiredService<CourseStore>());
        services.AddScoped<IUnitOfWork>(s => s.GetRequiredService<CourseStore>());
        services.AddScoped<CourseUseCases>();
        services.AddScoped<ITeacherCourseScopes, TeacherCourseScopeStore>();
        services.AddScoped<TeacherCourseScopeUseCases>();
        services.AddScoped<ITeacherAnalytics, TeacherAnalyticsStore>();
        services.AddScoped<TeacherAnalyticsUseCases>();
        services.AddScoped<IAdminAnalytics, AdminAnalyticsStore>();
        services.AddScoped<IScoringPolicies, ScoringPolicyStore>();
        services.AddScoped<DemoMediaPolicy>();
        services.AddScoped<IStudyMedia, StudyMediaStore>();
        services.AddScoped<IDraftPreviewReader, DraftPreviewReader>();
        services.AddScoped<DraftPreviewUseCases>();
        services.AddScoped<IAdminReviewQueries, AdminReviewStore>();
        services.AddScoped<AdminReviewQueue>();
        services.AddScoped<EnrollmentStore>();
        services.AddScoped<IEnrollmentRepository>(s => s.GetRequiredService<EnrollmentStore>());
        services.AddScoped<IEnrollmentQueries>(s => s.GetRequiredService<EnrollmentStore>());
        services.AddScoped<EnrollmentUseCases>();
        services.AddScoped<ITeacherGuidance, TeacherGuidanceStore>();
        services.AddScoped<TeacherGuidanceUseCases>();
        services.AddScoped<CourseReviewEligibilityStore>();
        services.AddScoped<ICourseReviewEligibility>(s => s.GetRequiredService<CourseReviewEligibilityStore>());
        services.AddScoped<ICourseReviewRepository>(s => s.GetRequiredService<CourseReviewEligibilityStore>());
        services.AddScoped<CourseReviewUseCases>();
        services.AddScoped<ICourseFeedback, CourseFeedbackStore>();
        services.AddScoped<ILearningProfileRepository, LearningProfileStore>();
        services.AddScoped<LearnerOnboarding>();
        services.AddScoped<LearningProfileUseCases>();
        services.AddScoped<StudyDayStore>();
        services.AddScoped<IDailyPlanStore, DailyPlanStore>();
        services.AddScoped<DailyPlanUseCases>();
        services.AddScoped<IStudyDayQueries>(s => s.GetRequiredService<StudyDayStore>());
        services.AddScoped<IStudyDayCheckIn>(s => s.GetRequiredService<StudyDayStore>());
        services.AddScoped<StudyDayCheckInUseCases>();
        services.AddScoped<IStudyActivityCommit>(s => s.GetRequiredService<StudyDayStore>());
        services.AddScoped<IStudyPreferenceCommit>(s => s.GetRequiredService<StudyDayStore>());
        services.AddSingleton<ITimeZoneCatalogue, IanaTimeZoneCatalogue>();
        services.AddScoped<SessionStore>();
        services.AddScoped<ISessionRepository>(s => s.GetRequiredService<SessionStore>());
        services.AddScoped<ISessionQueries>(s => s.GetRequiredService<SessionStore>());
        services.AddScoped<SessionUseCases>();
        services.AddScoped<ILessonCompletionUnitOfWork, LessonCompletionStore>();
        services.AddScoped<ProgressStore>();
        services.AddScoped<IProgressQueries>(s => s.GetRequiredService<ProgressStore>());
        services.AddScoped<ILearnerHomeQueries>(s => s.GetRequiredService<ProgressStore>());
        services.AddScoped<ProgressUseCases>();
        services.AddScoped<LearnerHomeUseCases>();
        services.AddSingleton(LeaderboardAliases.Load(directory));
        services.AddScoped<ILeaderboardQueries, SqlLeaderboardQueries>();
        services.AddScoped<LeaderboardUseCases>();
        services.AddScoped<SqlCurriculumStore>();
        services.AddScoped<ICurriculumQueries>(s => s.GetRequiredService<SqlCurriculumStore>());
        services.AddScoped<ICurriculumSelections>(s => s.GetRequiredService<SqlCurriculumStore>());
        services.AddScoped<CurriculumUseCases>();
        services.AddScoped<VocabularyStore>();
        services.AddScoped<IVocabularyRepository>(s => s.GetRequiredService<VocabularyStore>());
        services.AddScoped<IVocabularyQueries>(s => s.GetRequiredService<VocabularyStore>());
        services.AddScoped<IVocabularyUnitOfWork>(s => s.GetRequiredService<VocabularyStore>());
        services.AddScoped<VocabularyUseCases>();
        services.AddScoped<IVocabularyCollectionQueries, SqlVocabularyCollections>();
        services.AddScoped<VocabularyCollectionUseCases>();
        services.AddScoped<ReviewStore>();
        services.AddScoped<IReviewStore>(s => s.GetRequiredService<ReviewStore>());
        services.AddScoped<IReviewQueries>(s => s.GetRequiredService<ReviewStore>());
        services.AddScoped<ReviewUseCases>();
        services.AddScoped<IDictionaryCatalogue, SqlDictionaryCatalogue>();
        services.AddScoped<DictionaryUseCases>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
