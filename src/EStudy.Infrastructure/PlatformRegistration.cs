using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Identity;
using EStudy.Application.Identity.Profiles;
using EStudy.Application.Identity.V2;
using EStudy.Application.Retention.Cards;
using EStudy.Application.Retention.Lexicon;
using EStudy.Application.Social;
using EStudy.Infrastructure.Classroom;
using EStudy.Infrastructure.Engagement.Planning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Identity.Profiles;
using EStudy.Infrastructure.Identity.V2;
using EStudy.Infrastructure.Learning.Attempts;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Platform;
using EStudy.Infrastructure.Retention.Cards;
using EStudy.Infrastructure.Retention.Lexicon;
using EStudy.Infrastructure.Social;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure;

public static class PlatformRegistration
{
    public static IServiceCollection AddPlatform(
        this IServiceCollection services,
        string connection
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connection);
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.TryAddSingleton<TimeProvider>(new PlatformClock());
        services.AddDbContext<PlatformDbContext>(options =>
            options
                .UseSqlServer(connection)
                .ReplaceService<
                    Microsoft.EntityFrameworkCore.Infrastructure.IModelCacheKeyFactory,
                    PlatformModelKey
                >()
        );
        services
            .AddIdentityCore<IdentityUser<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<PlatformDbContext>();
        services.AddScoped<IPlatformSession, PlatformSession>();
        services.AddScoped<IProfileStore, ProfileStore>();
        services.AddScoped<IPlatformCredentials, PlatformCredentials>();
        services.AddScoped<AccountService>();
        services.AddSingleton<IIdentityTokenCodec, IdentityTokenCodec>();
        services.AddScoped<IV2IdentityStore, SqlV2IdentityStore>();
        services.AddScoped<IPlanningStore, PlanningStore>();
        services.AddScoped<IXpStore, XpStore>();
        services.AddScoped<StudyCalendar>();
        services.AddScoped<StudyAwards>();
        services.AddScoped<IStudyAwards>(sp =>
            sp.GetRequiredService<StudyAwards>()
        );
        services.AddScoped<PlanningService>();
        services.AddScoped<XpService>();
        services.AddScoped<ICardStore, CardStore>();
        services.AddScoped<ILexiconStore, LexiconStore>();
        services.AddScoped<ISocialStore, SocialStore>();
        services.AddScoped<CardService>();
        services.AddScoped<LexiconService>();
        services.AddScoped<SocialService>();
        return services.AddClassroomAndCatalog().AddLearningAttempts();
    }

    public static IServiceCollection AddPlatform(
        this IServiceCollection services,
        string connection,
        IConfiguration config,
        IHostEnvironment environment
    )
    {
        services.AddPlatform(connection);
        services.AddSingleton(new PlatformModel(true));
        services.AddScoped(sp =>
            ActivatorUtilities.CreateInstance<StudyAwards>(sp, true)
        );
        services
            .AddIdentityCore<IdentityUser<Guid>>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<PasswordResetTokenProvider>(
                PasswordResetTokenProvider.ProviderName
            );
        services.Configure<IdentityOptions>(o =>
            o.Tokens.PasswordResetTokenProvider =
                PasswordResetTokenProvider.ProviderName
        );
        services.AddDataProtection().SetApplicationName("EStudy.V2");
        services.AddSingleton(SmtpSettings.Read(config, environment));
        services.AddScoped<SmtpConfirmationDelivery>();
        services.AddScoped<IConfirmationDelivery>(provider =>
            provider.GetRequiredService<SmtpConfirmationDelivery>()
        );
        services.AddScoped<IPasswordRecoveryDelivery>(sp =>
            sp.GetRequiredService<SmtpConfirmationDelivery>()
        );
        services.AddScoped(sp =>
            ActivatorUtilities.CreateInstance<CardService>(sp, true)
        );
        services.AddScoped<V2IdentityService>();
        services.AddScoped<ICommandStore, CommandStore>();
        services.AddScoped<PlatformCommand>();
        services.AddScoped<
            EStudy.Application.Catalog.IVocabularyQueries,
            EStudy.Infrastructure.Catalog.VocabularyQueries
        >();
        services.AddScoped<
            EStudy.Application.Catalog.IUploadQueries,
            EStudy.Infrastructure.Catalog.UploadQueries
        >();
        services.AddScoped<
            EStudy.Application.Classroom.IEnrollmentQueries,
            EStudy.Infrastructure.Classroom.EnrollmentQueries
        >();
        services.AddScoped<
            EStudy.Application.Social.IInboxQueries,
            EStudy.Infrastructure.Social.InboxQueries
        >();
        services.AddScoped<IAdminDelivery>(sp =>
            sp.GetRequiredService<SmtpConfirmationDelivery>()
        );
        services.AddScoped<IAdminInvitations, AdminInvitations>();
        services.AddScoped<AdminAccess>();
        services.AddScoped<IWorkspaceStore, WorkspaceStore>();
        services.AddScoped<WorkspaceService>();
        services.AddScoped<GroupService>();
        services.AddScoped<
            EStudy.Application.Learning.Knowledge.IEvidenceStore,
            EStudy.Infrastructure.Learning.Knowledge.EvidenceStore
        >();
        services.AddScoped<EStudy.Application.Learning.Knowledge.LearningRecord>();
        services.AddScoped<
            EStudy.Application.Learning.Knowledge.ICheckStore,
            EStudy.Infrastructure.Learning.Knowledge.CheckStore
        >();
        services.AddScoped<EStudy.Application.Learning.Knowledge.AssessmentService>();
        services.AddScoped<
            EStudy.Application.Learning.Knowledge.ISuggestionStore,
            EStudy.Infrastructure.Learning.Knowledge.SuggestionStore
        >();
        services.AddScoped<EStudy.Application.Learning.Knowledge.Suggestions>();
        services.AddScoped<
            EStudy.Application.Learning.Knowledge.IKnowledgeStore,
            EStudy.Infrastructure.Learning.Knowledge.KnowledgeStore
        >();
        services.AddScoped<EStudy.Application.Learning.Knowledge.KnowledgeEditor>();
        services.AddScoped<ITaskRepairStore, TaskRepairStore>();
        services.AddScoped<TaskRepair>();
        services.AddScoped<IGoogleIdentity, GoogleIdentity>();
        services.AddScoped<GoogleIdentityService>();
        services.AddScoped<EStudy.Application.Catalog.VocabularyPublisher>();
        services.AddScoped<EStudy.Application.Catalog.PlatformMedia>();
        services.AddScoped<EStudy.Application.Classroom.AdmissionService>();
        services.AddScoped<
            EStudy.Application.Identity.Profiles.IManagementQueries,
            EStudy.Infrastructure.Identity.Profiles.ManagementQueries
        >();
        services.AddScoped<
            EStudy.Application.Retention.Lexicon.IDictionaryQueries,
            EStudy.Infrastructure.Retention.Lexicon.DictionaryQueries
        >();
        services.AddScoped<
            EStudy.Application.Retention.Cards.IFlashcardQueries,
            EStudy.Infrastructure.Retention.Cards.FlashcardQueries
        >();
        services.AddScoped<
            EStudy.Application.Catalog.ILibraryQueries,
            EStudy.Infrastructure.Catalog.LibraryQueries
        >();
        return services;
    }
}
