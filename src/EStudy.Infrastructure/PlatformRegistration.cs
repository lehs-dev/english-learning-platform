using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Identity.Profiles;
using EStudy.Application.Retention.Cards;
using EStudy.Application.Retention.Lexicon;
using EStudy.Application.Social;
using EStudy.Infrastructure.Classroom;
using EStudy.Infrastructure.Engagement.Planning;
using EStudy.Infrastructure.Identity.Profiles;
using EStudy.Infrastructure.Learning.Attempts;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Platform;
using EStudy.Infrastructure.Retention.Cards;
using EStudy.Infrastructure.Retention.Lexicon;
using EStudy.Infrastructure.Social;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
}
