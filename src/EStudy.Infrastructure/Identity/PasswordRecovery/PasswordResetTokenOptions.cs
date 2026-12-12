using Microsoft.AspNetCore.Identity;

namespace EStudy.Infrastructure.Identity;

// Distinct provider name and protection purpose; does not shorten UC-01 confirmation tokens.
internal sealed class PasswordResetTokenOptions
    : DataProtectionTokenProviderOptions
{
    public PasswordResetTokenOptions()
    {
        Name = "EStudy.PasswordReset.v1";
        TokenLifespan = TimeSpan.FromMinutes(30);
    }
}
