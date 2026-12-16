using System.Security.Cryptography;
using System.Text.Json;

namespace EStudy.Infrastructure.Identity;

internal sealed class AdminMfaFactor
{
    private AdminMfaFactor() { }

    internal AdminMfaFactor(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }
    public string ProtectedSecret { get; private set; } = null!;
    public long LastAcceptedStep { get; private set; } = -1;
    public string RecoveryHashes { get; private set; } = "[]";
    public DateTimeOffset UpdatedAt { get; private set; }

    internal string[] Replace(
        string protectedSecret,
        long acceptedStep,
        DateTimeOffset now
    )
    {
        ProtectedSecret = protectedSecret;
        LastAcceptedStep = acceptedStep;
        UpdatedAt = now;
        var codes = Enumerable
            .Range(0, 10)
            .Select(_ =>
                Convert.ToHexString(RandomNumberGenerator.GetBytes(16))
            )
            .ToArray();
        RecoveryHashes = JsonSerializer.Serialize(
            codes.Select(TotpCodes.RecoveryHash)
        );
        return codes;
    }

    internal void ConsumeStep(long step, DateTimeOffset now)
    {
        if (step <= LastAcceptedStep)
            throw new InvalidOperationException("TOTP step already consumed.");
        LastAcceptedStep = step;
        UpdatedAt = now;
    }

    internal bool ConsumeRecovery(string? code, DateTimeOffset now)
    {
        if (code is not { Length: 32 } || code.Any(c => !Uri.IsHexDigit(c)))
            return false;
        var hash = Convert.FromHexString(TotpCodes.RecoveryHash(code));
        var stored = JsonSerializer.Deserialize<List<string>>(RecoveryHashes)
            ?? [];
        var index = stored.FindIndex(value =>
            CryptographicOperations.FixedTimeEquals(
                hash,
                Convert.FromHexString(value)
            )
        );
        if (index < 0)
            return false;
        stored.RemoveAt(index);
        RecoveryHashes = JsonSerializer.Serialize(stored);
        UpdatedAt = now;
        return true;
    }
}
