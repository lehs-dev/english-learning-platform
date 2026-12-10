using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.UnitTests;

public sealed class PasswordResetTokenTests
{
    [Fact]
    public async Task Reset_provider_has_thirty_minute_policy_and_rejects_expired_wrong_purpose_or_stamp()
    {
        // UserStore property reads only; no SQL connection or fake relational persistence.
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<StudyDbContext>(o => o.UseSqlServer("Server=localhost;Database=EStudyTokenFixture;Integrated Security=true"));
        services.AddIdentityCore<IdentityUser<Guid>>().AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<StudyDbContext>();
        using var serviceProvider = services.BuildServiceProvider();
        using var scope = serviceProvider.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var protection = new EphemeralDataProtectionProvider();
        var settings = new PasswordResetTokenOptions();
        Assert.Equal(TimeSpan.FromMinutes(30), settings.TokenLifespan);
        var provider = new PasswordResetTokenProvider(protection, Options.Create(settings),
            NullLogger<DataProtectorTokenProvider<IdentityUser<Guid>>>.Instance);
        var user = new IdentityUser<Guid> { Id = Guid.NewGuid(), SecurityStamp = Guid.NewGuid().ToString() };
        var token = await provider.GenerateAsync("ResetPassword", users, user);
        Assert.True(await provider.ValidateAsync("ResetPassword", token, users, user));
        Assert.False(await provider.ValidateAsync("EmailConfirmation", token, users, user));

        // Test-only expired validation options exercise framework expiry without a 30-minute sleep.
        // Production options above remain fixed at 30 minutes.
        var expired = new PasswordResetTokenProvider(protection,
            Options.Create(new PasswordResetTokenOptions { TokenLifespan = TimeSpan.FromTicks(-1) }),
            NullLogger<DataProtectorTokenProvider<IdentityUser<Guid>>>.Instance);
        Assert.False(await expired.ValidateAsync("ResetPassword", token, users, user));
        user.SecurityStamp = Guid.NewGuid().ToString();
        Assert.False(await provider.ValidateAsync("ResetPassword", token, users, user));
    }
}
