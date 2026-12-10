using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Identity;

// Distinct provider name and protection purpose; does not shorten UC-01 confirmation tokens.
internal sealed class PasswordResetTokenOptions : DataProtectionTokenProviderOptions
{
    public PasswordResetTokenOptions()
    {
        Name = "EStudy.PasswordReset.v1";
        TokenLifespan = TimeSpan.FromMinutes(30);
    }
}

internal sealed class PasswordResetTokenProvider(IDataProtectionProvider protection,
    IOptions<PasswordResetTokenOptions> options, ILogger<DataProtectorTokenProvider<IdentityUser<Guid>>> logger)
    : DataProtectorTokenProvider<IdentityUser<Guid>>(protection, options, logger)
{
    internal const string ProviderName = "EStudy.PasswordReset";
}
