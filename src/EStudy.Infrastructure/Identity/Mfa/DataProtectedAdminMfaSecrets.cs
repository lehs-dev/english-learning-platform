using System.Security.Cryptography;
using EStudy.Application.Identity;
using Microsoft.AspNetCore.DataProtection;

namespace EStudy.Infrastructure.Identity;

internal sealed class DataProtectedAdminMfaSecrets(
    IDataProtectionProvider protection
) : IAdminMfaSecretProvider
{
    public IAdminMfaEnrollmentSecret CreateEnrollment(Guid userId)
    {
        var secret = RandomNumberGenerator.GetBytes(20);
        try
        {
            var protectedSecret = Convert.ToBase64String(
                Protector(userId).Protect(secret)
            );
            return new ProtectedAdminMfaEnrollmentSecret(
                secret,
                protectedSecret
            );
        }
        catch
        {
            CryptographicOperations.ZeroMemory(secret);
            throw;
        }
    }

    public long? MatchTotp(
        Guid userId,
        string protectedSecret,
        string? code,
        DateTimeOffset now,
        long previouslyAcceptedStep
    )
    {
        var raw = Protector(userId)
            .Unprotect(Convert.FromBase64String(protectedSecret));
        try
        {
            return TotpCodes.Match(raw, code, now, previouslyAcceptedStep);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(raw);
        }
    }

    private IDataProtector Protector(Guid userId) =>
        protection.CreateProtector(
            "EStudy.AdminMfa.Totp.v1",
            userId.ToString("D")
        );
}
