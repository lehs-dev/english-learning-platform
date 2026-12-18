using EStudy.Application.Common;
using EStudy.Domain.Catalog;
using static EStudy.Application.Classroom.ClassroomAccess;

namespace EStudy.Application.Catalog;

public sealed class LearningPathService(
    ILearningPathStore store,
    IPlatformSession session,
    TimeProvider clock
)
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public async Task<LearningPathVersion> DraftAsync(
        Guid actor,
        Guid? pathKey,
        PathDraft input,
        CancellationToken ct,
        byte[]? previous = null
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var key = pathKey ?? Guid.NewGuid();
        await session.LockAsync($"path:{key:D}", ct);
        await session.RequireAsync(actor, "selfstudy.edit", ct);
        var latest = pathKey.HasValue
            ? await store.LatestAsync(key, ct) ?? throw Missing()
            : null;
        if (previous != null)
        {
            if (latest?.State != "Draft")
                throw new UseCaseException(
                    409,
                    "resource.changed",
                    "Reload the latest draft."
                );
            PlatformConcurrency.Check(latest.Stamp, previous);
        }
        var draft = LearningPathVersion.Draft(
            key,
            checked((latest?.VersionNo ?? 0) + 1),
            actor,
            input.Code,
            input.Title,
            input.Kind,
            input.MinLevel,
            input.MaxLevel,
            input.TopicId,
            input.ExtendsPathId,
            input.Accent
        );
        var ids = input
            .Groups.SelectMany(g => g.Items)
            .Select(i => i.LessonId)
            .Distinct()
            .ToArray();
        var lessons = (await store.LessonsAsync(ids, ct)).ToDictionary(l =>
            l.Id
        );
        store.Add(draft);
        await session.SaveAsync(ct);
        var groups = input
            .Groups.Select(
                (g, i) =>
                    draft.AddGroup(i + 1, g.Title, g.Cefr, g.TopicId, g.Skill)
            )
            .ToList();
        foreach (var group in groups)
            store.Add(group);
        await session.SaveAsync(ct);
        for (var i = 0; i < groups.Count; i++)
        {
            var items = input.Groups[i].Items;
            for (var j = 0; j < items.Count; j++)
            {
                var lesson = lessons.GetValueOrDefault(items[j].LessonId)
                    ?? throw Missing();
                store.Add(
                    draft.AddItem(groups[i], lesson, j + 1, items[j].DayHint)
                );
            }
        }
        session.Audit(
            actor,
            "path.draft",
            "Path",
            draft.Id.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return draft;
    }

    public async Task<LearningPathVersion> PublishAsync(
        Guid actor,
        Guid pathKey,
        long pathId,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"path:{pathKey:D}", ct);
        await session.RequireAsync(actor, "selfstudy.publish", ct);
        var draft = await store.FindAsync(pathKey, pathId, ct)
            ?? throw Missing();
        RequireCurrent(draft.Stamp, stamp);
        var live = await store.LiveAsync(pathKey, ct);
        if (
            (await store.LatestAsync(pathKey, ct))?.Id != pathId
            || !await store.AllAvailableAsync(pathId, ct)
        )
            throw new UseCaseException(
                409,
                "catalog.path_not_ready",
                "Publish only the latest draft with available lessons."
            );
        var groups = await store.GroupsAsync(pathId, ct);
        var items = await store.ItemsAsync(pathId, ct);
        if (live != null && live.Id != pathId)
        {
            live.Archive();
            await session.SaveAsync(ct);
        }
        draft.Publish(UtcNow, groups, items);
        session.Audit(
            actor,
            "path.publish",
            "Path",
            pathId.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return draft;
    }

    public async Task HideAsync(
        Guid actor,
        Guid pathKey,
        long pathId,
        byte[] stamp,
        string reason,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"path:{pathKey:D}", ct);
        await session.RequireAsync(actor, "selfstudy.publish", ct);
        var path = await store.FindAsync(pathKey, pathId, ct)
            ?? throw Missing();
        RequireCurrent(path.Stamp, stamp);
        path.Hide();
        session.Audit(
            actor,
            "path.hide",
            "Path",
            path.Id.ToString(),
            Reason(reason),
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
    }
}
