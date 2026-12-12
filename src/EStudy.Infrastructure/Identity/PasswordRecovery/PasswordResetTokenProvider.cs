using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Identity;

internal sealed class PasswordResetTokenProvider(
    IDataProtectionProvider protection,
    IOptions<PasswordResetTokenOptions> options,
    ILogger<DataProtectorTokenProvider<IdentityUser<Guid>>> logger
) : DataProtectorTokenProvider<IdentityUser<Guid>>(protection, options, logger)
{
    internal const string ProviderName = "EStudy.PasswordReset";
}
