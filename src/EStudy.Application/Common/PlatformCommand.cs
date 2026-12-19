using EStudy.Application.Identity.V2;

namespace EStudy.Application.Common;

public sealed class PlatformCommand(
    IPlatformSession session,
    ICommandStore store,
    V2IdentityService identity,
    TimeProvider clock
)
{
    public V2IdentitySnapshot User { get; private set; } = null!;
    public Guid Browser { get; private set; }
    public DateTime Utc => clock.GetUtcNow().UtcDateTime;
    public DateOnly Today => DateOnly.FromDateTime(Utc.AddHours(7));

    public Task<CommandReceipt> ExecuteAsync(
        Guid actor,
        Guid browser,
        string access,
        bool device,
        Guid? key,
        byte[] fingerprint,
        Func<Task<CommandReceipt>> run,
        Func<CommandReceipt, Task>? replay,
        CancellationToken ct
    )
    {
        // Joined study services cannot roll back an enclosing API transaction.
        // Retry only receipted study writes, after disposal has cleared tracked entities.
        return key.HasValue && access is "learner" or "attempt"
            ? ReceiptRetry.RunAsync(session, ExecuteOnceAsync, ct)
            : ExecuteOnceAsync();

        async Task<CommandReceipt> ExecuteOnceAsync()
        {
            await using var tx = await session.BeginAsync(ct);
            Browser = browser;
            if (
                access != "public"
                && (access != "optional" || actor != Guid.Empty)
            )
            {
                if (actor == Guid.Empty)
                    throw new UseCaseException(
                        401,
                        "session.expired",
                        "Sign in again."
                    );
                if (key != null)
                    await session.LockAsync($"command:{actor:D}:{key:D}", ct);
                if (access is "learner" or "attempt" or "verified" || device)
                    await session.LockAsync($"learner:{actor:D}", ct);
                User = await identity.RequireAsync(actor, ct);
                if (!User.EmailVerified)
                    throw new UseCaseException(
                        403,
                        "account.email_unverified",
                        "Confirm your email."
                    );
                if (access is "learner" or "attempt" or "verified")
                {
                    if (User.AccountKind != "Learner")
                        throw Denied();
                    if (access != "verified" && !User.Onboarded)
                        throw new UseCaseException(
                            403,
                            "learner.onboarding_required",
                            "Set up a plan."
                        );
                    await session.RequireAsync(actor, "study.learn", ct);
                }
                if (access.StartsWith("admin:", StringComparison.Ordinal))
                {
                    if (User.AccountKind != "Admin")
                        throw Denied();
                    await session.RequireAsync(actor, "admin.access", ct);
                    await session.RequireAsync(actor, access[6..], ct);
                }
                if (access == "social")
                    await session.RequireAsync(actor, "social.use", ct);
                if (
                    access is "teacher" or "owner"
                    && User.AccountKind != "Teacher"
                )
                    throw Denied();
                if (device && (await CurrentAsync(ct))?.Browser != browser)
                    throw Denied();
            }
            if (
                key is Guid id
                && await store.LoadAsync(actor, id, ct) is { } old
            )
            {
                if (!old.Fingerprint.AsSpan().SequenceEqual(fingerprint))
                    throw new UseCaseException(
                        409,
                        "request.key_conflict",
                        "Use a new request key."
                    );
                if (replay != null)
                    await replay(old);
                await tx.CommitAsync(ct);
                return old;
            }
            var result = await run();
            if (key is Guid request)
                await store.SaveAsync(actor, request, result, ct);
            await tx.CommitAsync(ct);
            return result;
        }
    }

    private async Task<DeviceLease?> CurrentAsync(CancellationToken ct)
    {
        var lease = await store.DeviceAsync(User.UserId, ct);
        return lease?.ExpiresAt > Utc ? lease : null;
    }

    public async Task<DeviceLease> ClaimAsync(
        Guid? transfer,
        Func<Guid, string> protect,
        CancellationToken ct
    )
    {
        if (Browser == Guid.Empty)
            throw Denied();
        var lease = await CurrentAsync(ct);
        if (
            transfer != null
            && (
                lease == null
                || lease.LeaseId != transfer
                || lease.Browser == Browser
            )
        )
            throw new UseCaseException(
                409,
                "learning.transfer_expired",
                "Claim this device again."
            );
        if (lease != null && lease.Browser != Browser && transfer == null)
            throw new UseCaseException(
                409,
                "learning.device_in_use",
                "Confirm transfer.",
                new Dictionary<string, object?>
                {
                    { "transferToken", protect(lease.LeaseId) },
                }
            );
        var next = new DeviceLease(
            Browser,
            lease?.Browser == Browser ? lease.LeaseId : Guid.NewGuid(),
            Utc.AddSeconds(120)
        );
        await store.ReplaceAsync(User.UserId, next, ct);
        return next;
    }

    public async Task ReleaseAsync(Guid leaseId, CancellationToken ct)
    {
        var lease = await CurrentAsync(ct);
        if (lease?.Browser != Browser || lease.LeaseId != leaseId)
            throw Denied();
        await store.ReplaceAsync(User.UserId, null, ct);
    }

    private static UseCaseException Denied() =>
        new(403, "platform.forbidden", "No access.");
}
