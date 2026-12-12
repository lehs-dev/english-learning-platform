using System.Security.Cryptography;
using EStudy.Application.Identity;

namespace EStudy.Infrastructure.Identity;

internal sealed class ProtectedAdminMfaEnrollmentSecret(
    byte[] secret,
    string protectedSecret
) : IAdminMfaEnrollmentSecret
{
    public string ProtectedSecret { get; } = protectedSecret;

    public string ReadSetupKey() => TotpCodes.EncodeBase32(secret);

    public void Dispose() => CryptographicOperations.ZeroMemory(secret);
}
