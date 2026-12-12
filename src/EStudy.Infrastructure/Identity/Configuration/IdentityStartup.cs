using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity;

public static class IdentityStartup
{
    public static void ValidateIdentityStartup(this IServiceProvider services)
    {
        // Resolve immutable settings before listening, rather than after account commit.
        _ = services.GetRequiredService<SmtpSettings>();
        // Force key ring initialization before accepting requests.
        _ = services
            .GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("EStudy.Startup")
            .Protect("startup");
    }
}
