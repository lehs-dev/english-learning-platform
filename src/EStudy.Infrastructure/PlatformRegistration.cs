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
            options.UseSqlServer(connection)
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
        services.AddScoped(sp =>
            ActivatorUtilities.CreateInstance<StudyAwards>(sp, true)
        );
        services
            .AddIdentityCore<IdentityUser<Guid>>()
            .AddDefaultTokenProviders();
        services.AddDataProtection().SetApplicationName("EStudy.V2");
        services.AddSingleton(SmtpSettings.Read(config, environment));
        services.AddScoped<SmtpConfirmationDelivery>();
        services.AddScoped<IConfirmationDelivery>(provider =>
            provider.GetRequiredService<SmtpConfirmationDelivery>()
        );
        services.AddScoped<V2IdentityService>();
        services.AddScoped<ICommandStore, CommandStore>();
        services.AddScoped<PlatformCommand>();
        return services;
    }
}
