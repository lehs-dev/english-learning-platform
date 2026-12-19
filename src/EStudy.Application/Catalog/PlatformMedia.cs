using EStudy.Application.Common;
using EStudy.Application.Identity.Profiles;
using EStudy.Application.Identity.V2;
using EStudy.Application.Learning.Attempts;
using EStudy.Application.Retention.Lexicon;
using EStudy.Domain.Catalog;

namespace EStudy.Application.Catalog;

public sealed class PlatformMedia(
    IUploadQueries files,
    ICatalogStore store,
    IPlatformSession session,
    TimeProvider clock,
    IManagementQueries accounts,
    AttemptService attempts,
    ILexiconStore lexicon
)
{
    public async Task<Asset> UploadAsync(
        V2IdentitySnapshot user,
        string kind,
        string purpose,
        string mime,
        byte[] bytes,
        CancellationToken ct
    )
    {
        var right = purpose switch
        {
            "Credential"
                when kind == "Image" && user.AccountKind == "Learner" =>
                "teacher.apply",
            "Lesson" when user.AccountKind == "Teacher" => "lesson.edit.own",
            "Lesson" when user.AccountKind == "Admin" => "selfstudy.edit",
            "Dictionary" or "Pronunciation" when kind == "Audio" =>
                "selfstudy.edit",
            _ => throw Invalid(),
        };
        await session.RequireAsync(user.UserId, right, ct);
        if (
            !mime.StartsWith(
                kind.ToLowerInvariant() + "/",
                StringComparison.Ordinal
            )
        )
            throw Invalid();
        var inspection = await files.InspectAsync(mime, bytes, ct);
        if (!inspection.Valid)
            throw Invalid();
        var asset = Asset.Register(
            user.UserId,
            kind,
            $"{purpose}/{Guid.NewGuid():N}",
            null,
            null,
            inspection.DurationMs,
            clock.GetUtcNow().UtcDateTime
        );
        asset.Approve();
        store.Add(asset);
        await session.SaveAsync(ct);
        await files.SaveAsync(asset.Id, mime, bytes, ct);
        session.Audit(
            user.UserId,
            "asset.register",
            "Asset",
            asset.Id.ToString(),
            null,
            asset.CreatedAt
        );
        await session.SaveAsync(ct);
        return asset;
    }

    public async Task<Asset> StatusAsync(
        V2IdentitySnapshot user,
        long id,
        CancellationToken ct
    )
    {
        var asset = await store.AssetAsync(id, ct) ?? throw Missing();
        if (
            asset.UploadedBy != user.UserId
            && !user.Permissions.Contains(
                asset.Location.StartsWith(
                    "Credential/",
                    StringComparison.Ordinal
                )
                    ? "teacher.manage"
                    : "lesson.read.all"
            )
        )
            throw Missing();
        return asset;
    }

    public async Task<AssetContent> CredentialAsync(
        V2IdentitySnapshot actor,
        Guid target,
        long id,
        CancellationToken ct
    )
    {
        if (
            actor.UserId != target
            && !actor.Permissions.Contains("teacher.manage")
        )
            throw Missing();
        if (!(await accounts.CredentialsAsync(target, ct)).Contains(id))
            throw Missing();
        var asset = await StatusAsync(actor, id, ct);
        if (
            asset.UploadedBy != target
            || !asset.Location.StartsWith(
                "Credential/",
                StringComparison.Ordinal
            )
        )
            throw Missing();
        return await files.ReadAsync(id, ct) ?? throw Missing();
    }

    public async Task<AssetContent> LessonAsync(
        Guid actor,
        long attempt,
        long id,
        CancellationToken ct
    )
    {
        var path = await attempts.ResolveAttemptMediaAsync(
            actor,
            attempt,
            id,
            ct
        );
        // A lesson can reference an existing public pronunciation sample.
        // ResolveAttemptMediaAsync has already checked actor, pinned block and asset.
        if (
            path.StartsWith("Dictionary/", StringComparison.Ordinal)
            || path.StartsWith("Pronunciation/", StringComparison.Ordinal)
        )
            return await AudioAsync(id, ct);
        if (!path.StartsWith("Lesson/", StringComparison.Ordinal))
            throw Missing();
        return await files.ReadAsync(id, ct) ?? throw Missing();
    }

    public async Task<AssetContent> AudioAsync(long id, CancellationToken ct)
    {
        if (await lexicon.AudioLocationAsync(id, ct) == null)
            throw Missing();
        return await files.ReadAsync(id, ct) ?? throw Missing();
    }

    private static UseCaseException Missing() =>
        new(404, "content.not_found", "Media unavailable.");

    private static UseCaseException Invalid() =>
        new(422, "studio.invalid_asset", "Unsupported upload.");
}
