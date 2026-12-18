using System.Security.Cryptography;
using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Identity.V2;

public sealed class GoogleIdentityService(
    IGoogleIdentity google,
    IV2IdentityStore store,
    V2IdentityService identity,
    IPlatformSession session,
    IConfirmationDelivery delivery
)
{
    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<(string Location, string? Token)> FinishAsync(
        string subject,
        string email,
        bool verified,
        CancellationToken ct
    )
    {
        email = V2IdentityValidation.Email(email);
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 128)
            throw Expired();
        if (await google.LinkedAsync(subject) is Guid linked)
        {
            var profile = await identity.RequireAsync(linked, ct);
            if (!profile.EmailVerified)
                throw Expired();
            await store.SignInAsync(profile, false, ct);
            return ("/auth/complete", null);
        }
        var existing = await google.AccountAsync(email);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await google.StageAsync(
            Hash(token),
            new(subject, email, verified, existing),
            ct
        );
        return (
            existing.HasValue
                ? "/auth/google/verify-account"
                : "/auth/google/register",
            token
        );
    }

    public async Task<V2IdentitySnapshot> LinkAsync(
        Guid actor,
        string token,
        string? fresh,
        CancellationToken ct
    )
    {
        if (token.Length != 64 || fresh != Hash(token))
            throw Expired();
        await using var tx = await session.BeginAsync(ct);
        var proof = await google.TakeAsync(Hash(token), ct) ?? throw Expired();
        if (
            proof.Existing != actor
            || await google.AccountAsync(proof.Email) != actor
        )
            throw Expired();
        var profile = await identity.RequireAsync(actor, ct);
        if (!profile.EmailVerified)
            throw Expired();
        await google.AttachAsync(actor, proof.Subject);
        await tx.CommitAsync(ct);
        return profile;
    }

    public async Task<(Guid UserId, string NextStep)> RegisterAsync(
        string token,
        string handle,
        string displayName,
        CancellationToken ct
    )
    {
        if (token.Length != 64)
            throw Expired();
        await using var tx = await session.BeginAsync(ct);
        var proof = await google.TakeAsync(Hash(token), ct) ?? throw Expired();
        if (
            proof.Existing != null
            || await google.AccountAsync(proof.Email) != null
            || await google.LinkedAsync(proof.Subject) != null
        )
            throw Expired();
        var id = await google.CreateAsync(
            proof,
            V2IdentityValidation.Handle(handle),
            V2IdentityValidation.DisplayName(displayName),
            ct
        );
        await google.AttachAsync(id, proof.Subject);
        await tx.CommitAsync(ct);
        if (proof.Verified)
            await store.SignInAsync(
                await identity.RequireAsync(id, ct),
                false,
                ct
            );
        else if (await store.ResendAsync(proof.Email, ct) is { } confirm)
            await delivery.SendAsync(confirm, ct);
        return (id, proof.Verified ? "Onboarding" : "VerifyEmail");
    }

    private static UseCaseException Expired() =>
        new(409, "auth.link_expired", "Start sign-in again.");
}
