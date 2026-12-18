using EStudy.Application.Classroom;
using EStudy.Application.Common;
using EStudy.Domain.Catalog;
using static EStudy.Application.Classroom.ClassroomAccess;

namespace EStudy.Application.Catalog;

public sealed class CatalogService(
    ICatalogStore store,
    IPlatformSession session,
    TimeProvider clock,
    EStudy.Application.Engagement.Planning.TaskRepair? repair = null
)
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public async Task<Topic> CreateTopicAsync(
        Guid actor,
        string slug,
        string name,
        short position,
        long? parentId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync("catalog:topics", ct);
        await session.RequireAsync(actor, "selfstudy.edit", ct);
        var topic = Topic.Create(slug, name, position, parentId);
        store.Add(topic);
        await session.SaveAsync(ct);
        session.Audit(
            actor,
            "topic.create",
            "Topic",
            topic.Id.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return topic;
    }

    public async Task<Topic> MoveTopicAsync(
        Guid actor,
        long id,
        long? parentId,
        short position,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync("catalog:topics", ct);
        await session.RequireAsync(actor, "selfstudy.edit", ct);
        var topic = await store.TopicAsync(id, ct) ?? throw Missing();
        topic.Move(parentId, position, await store.ParentsAsync(ct));
        session.Audit(
            actor,
            "topic.move",
            "Topic",
            id.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return topic;
    }

    public async Task<Asset> RegisterAssetAsync(
        Guid actor,
        string kind,
        string location,
        string? source,
        string? license,
        int? durationMs,
        CancellationToken ct,
        bool teacherUpload = false
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(
            actor,
            teacherUpload ? "lesson.edit.own" : "selfstudy.edit",
            ct
        );
        var asset = Asset.Register(
            actor,
            kind,
            location,
            source,
            license,
            durationMs,
            UtcNow
        );
        store.Add(asset);
        await session.SaveAsync(ct);
        session.Audit(
            actor,
            "asset.register",
            "Asset",
            asset.Id.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return asset;
    }

    // Called after the media adapter confirms that the teacher's upload is ready.
    public async Task<Asset> CompleteUploadAsync(
        Guid teacher,
        long assetId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"asset:{assetId}", ct);
        await session.RequireAsync(teacher, "lesson.edit.own", ct);
        var asset = await store.AssetAsync(assetId, ct) ?? throw Missing();
        if (asset.UploadedBy != teacher)
            throw Missing();
        asset.Approve();
        session.Audit(
            teacher,
            "asset.ready",
            "Asset",
            assetId.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return asset;
    }

    public Task<Asset> ApproveAssetAsync(
        Guid actor,
        long id,
        CancellationToken ct
    ) => DecideAsync(actor, id, null, ct);

    public Task<Asset> BlockAssetAsync(
        Guid actor,
        long id,
        string reason,
        CancellationToken ct
    ) => DecideAsync(actor, id, Reason(reason), ct);

    private async Task<Asset> DecideAsync(
        Guid actor,
        long id,
        string? blockReason,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var owners =
            repair == null ? null : await repair.LockAsync(null, id, ct);
        await session.LockAsync($"asset:{id}", ct);
        await session.RequireAsync(
            actor,
            blockReason is null ? "selfstudy.publish" : "lesson.hide",
            ct
        );
        var asset = await store.AssetAsync(id, ct) ?? throw Missing();
        if (blockReason is null)
            asset.Approve();
        else
            asset.Block();
        session.Audit(
            actor,
            blockReason is null ? "asset.approve" : "asset.block",
            "Asset",
            id.ToString(),
            blockReason,
            UtcNow
        );
        await session.SaveAsync(ct);
        if (repair != null && blockReason != null)
            await repair.RepairAsync(null, id, owners!, ct);
        await tx.CommitAsync(ct);
        return asset;
    }
}
