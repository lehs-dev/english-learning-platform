using EStudy.Application.Classroom;
using EStudy.Application.Common;
using EStudy.Domain.Catalog;
using static EStudy.Application.Classroom.ClassroomAccess;

namespace EStudy.Application.Catalog;

public sealed class LessonService(
    ILessonStore store,
    IClassroomStore classes,
    IPlatformSession session,
    TimeProvider clock,
    EStudy.Application.Engagement.Planning.TaskRepair? repair = null
)
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public async Task<Lesson> CreateAsync(
        Guid actor,
        string module,
        long? classId,
        int? sortNo,
        Guid? sectionKey,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        if (classId is long id)
        {
            await session.LockAsync($"class:{id}", ct);
            // Append under the same lock as a move. Drafts and hidden lessons also occupy slots.
            if (module == "Class" && sortNo == null)
                sortNo = checked(await store.LastPositionAsync(id, ct) + 1);
        }
        var lesson = Lesson.Create(
            actor,
            module,
            classId,
            sortNo,
            sectionKey,
            UtcNow
        );
        await RequireEditorAsync(actor, lesson, false, ct);
        await CheckSectionAsync(lesson, ct);
        store.Add(lesson);
        await session.SaveAsync(ct);
        session.Audit(
            actor,
            "lesson.create",
            "Lesson",
            lesson.Id.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return lesson;
    }

    public async Task<Lesson> MoveAsync(
        Guid actor,
        long lessonId,
        byte[] stamp,
        int position,
        Guid? sectionKey,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var lesson = await LoadAsync(lessonId, ct);
        await RequireEditorAsync(actor, lesson, false, ct);
        RequireCurrent(lesson.Stamp, stamp);
        lesson.Move(position, sectionKey);
        await CheckSectionAsync(lesson, ct);
        session.Audit(
            actor,
            "lesson.move",
            "Lesson",
            lessonId.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return lesson;
    }

    public async Task<LessonVersion> DraftAsync(
        Guid actor,
        long lessonId,
        LessonDraft input,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var lesson = await LoadAsync(lessonId, ct);
        await RequireEditorAsync(actor, lesson, false, ct);
        if (await store.HasDraftAsync(lessonId, ct))
            throw new UseCaseException(
                409,
                "catalog.draft_exists",
                "Edit the existing draft."
            );
        var next = checked(await store.LastNumberAsync(lessonId, ct) + 1);
        var version = lesson.CreateDraft(
            next,
            actor,
            input.Title,
            input.Cefr,
            input.Minutes,
            input.CompletionRule == "Manual" && lesson.Module != "Class"
                ? "SelfPaced"
                : input.CompletionRule,
            UtcNow,
            input.SourceName,
            input.SourceUrl,
            input.SourcePublishedAt
        );
        store.Add(version);
        await session.SaveAsync(ct);
        await SavePartsAsync(actor, version, input, [], ct);
        session.Audit(
            actor,
            "lesson.draft",
            "LessonVersion",
            version.Id.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return version;
    }

    public async Task<LessonVersion> EditDraftAsync(
        Guid actor,
        long lessonId,
        long versionId,
        byte[] stamp,
        LessonDraft input,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var lesson = await LoadAsync(lessonId, ct);
        await RequireEditorAsync(actor, lesson, false, ct);
        var version = await VersionAsync(lessonId, versionId, stamp, ct);
        version.Edit(
            lesson,
            input.Title,
            input.Cefr,
            input.Minutes,
            input.CompletionRule == "Manual" && lesson.Module != "Class"
                ? "SelfPaced"
                : input.CompletionRule,
            input.SourceName,
            input.SourceUrl,
            input.SourcePublishedAt
        );
        var before = await store.PartsAsync(versionId, ct);
        await store.ClearDraftAsync(version, ct);
        await SavePartsAsync(actor, version, input, before, ct);
        session.Audit(
            actor,
            "lesson.edit",
            "LessonVersion",
            versionId.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return version;
    }

    public async Task<LessonVersion> PublishAsync(
        Guid actor,
        long lessonId,
        long versionId,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var lesson = await LoadAsync(lessonId, ct);
        await RequireEditorAsync(actor, lesson, true, ct);
        var draft = await VersionAsync(lessonId, versionId, stamp, ct);
        var parts = await store.PartsAsync(versionId, ct);
        draft.ValidatePublication(parts);
        var ids = parts
            .Select(x => x.Block.AssetId)
            .OfType<long>()
            .Distinct()
            .Order()
            .ToArray();
        var assets = (await store.AssetsAsync(ids, ct)).ToDictionary(a => a.Id);
        foreach (var part in parts)
        {
            if (part.Block.AssetId is long assetId)
                (
                    assets.GetValueOrDefault(assetId) ?? throw Missing()
                ).RequireUsable(
                    part.Block,
                    requireDuration: draft.CompletionRule
                        is not ("Manual" or "SelfPaced")
                );
        }
        if (await store.HasIssuesAsync(versionId, ct))
            throw new UseCaseException(
                409,
                "catalog.publish_issues",
                "Check media, dictionary references and lesson structure."
            );
        var live = await store.LiveAsync(lessonId, ct);
        if (live != null)
        {
            live.Retire();
            await session.SaveAsync(ct);
        }
        draft.Publish(actor, UtcNow, parts);
        session.Audit(
            actor,
            "lesson.publish",
            "LessonVersion",
            versionId.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return draft;
    }

    public async Task<LessonVersion> RetireAsync(
        Guid actor,
        long lessonId,
        long versionId,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var lesson = await LoadAsync(lessonId, ct);
        await RequireEditorAsync(actor, lesson, true, ct);
        var version = await VersionAsync(lessonId, versionId, stamp, ct);
        version.Retire();
        session.Audit(
            actor,
            "lesson.retire",
            "LessonVersion",
            versionId.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return version;
    }

    public async Task SetVisibilityAsync(
        Guid actor,
        long lessonId,
        byte[] stamp,
        string visibility,
        string reason,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var owners =
            repair == null ? null : await repair.LockAsync(lessonId, null, ct);
        var lesson = await LoadAsync(lessonId, ct);
        await session.RequireAsync(actor, "lesson.hide", ct);
        RequireCurrent(lesson.Stamp, stamp);
        lesson.SetVisibility(visibility);
        session.Audit(
            actor,
            "lesson.visibility",
            "Lesson",
            lessonId.ToString(),
            Reason(reason),
            UtcNow
        );
        await session.SaveAsync(ct);
        if (repair != null)
            await repair.RepairAsync(lessonId, null, owners!, ct);
        await tx.CommitAsync(ct);
    }

    public async Task BlockAsync(
        Guid actor,
        long lessonId,
        long versionId,
        byte[] stamp,
        string reason,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var owners =
            repair == null ? null : await repair.LockAsync(lessonId, null, ct);
        await LoadAsync(lessonId, ct);
        await session.RequireAsync(actor, "lesson.hide", ct);
        var version = await VersionAsync(lessonId, versionId, stamp, ct);
        version.Block();
        session.Audit(
            actor,
            "lesson.block",
            "LessonVersion",
            versionId.ToString(),
            Reason(reason),
            UtcNow
        );
        await session.SaveAsync(ct);
        if (repair != null)
            await repair.RepairAsync(lessonId, null, owners!, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<LessonPreview> PreviewAsync(
        Guid actor,
        long lessonId,
        long versionId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var lesson = await LoadAsync(lessonId, ct);
        var own =
            lesson.ClassId is long id
            && (await classes.FindAsync(id, ct))?.TeacherId == actor;
        await session.RequireAsync(
            actor,
            own ? "lesson.edit.own" : "lesson.read.all",
            ct
        );
        var version = await store.VersionAsync(lessonId, versionId, ct)
            ?? throw Missing();
        var parts = await store.PartsAsync(versionId, ct);
        if (!own)
        {
            session.Audit(
                actor,
                "lesson.read",
                "LessonVersion",
                versionId.ToString(),
                null,
                UtcNow
            );
            await session.SaveAsync(ct);
        }
        await tx.CommitAsync(ct);
        return new(lesson, version, parts);
    }

    private async Task SavePartsAsync(
        Guid actor,
        LessonVersion version,
        LessonDraft input,
        IReadOnlyList<LessonPart> before,
        CancellationToken ct
    )
    {
        var assetIds = input
            .Blocks.Where(b => b.AssetId != null)
            .Select(b => b.AssetId!.Value)
            .Distinct()
            .ToArray();
        if (assetIds.Length > 0)
        {
            var assets = await store.AssetsAsync(assetIds, ct);
            if (
                assets.Count != assetIds.Length
                || assets.Any(x =>
                    x.Location.StartsWith(
                        "Credential/",
                        StringComparison.Ordinal
                    )
                )
            )
                throw Missing();

            // Another editor can carry media forward on this lesson only.
            // Capture draft links before the old blocks are removed.
            var foreign = assets
                .Where(x =>
                    x.Location.StartsWith("Lesson/", StringComparison.Ordinal)
                    && x.UploadedBy != actor
                )
                .Select(x => x.Id)
                .ToHashSet();
            if (foreign.Count > 0)
            {
                var live = await store.LiveAsync(version.LessonId, ct);
                var allowed = before
                    .Select(p => (p.Block.AssetId, p.Block.Kind))
                    .ToHashSet();
                if (live != null)
                    allowed.UnionWith(
                        (await store.PartsAsync(live.Id, ct)).Select(p =>
                            (p.Block.AssetId, p.Block.Kind)
                        )
                    );
                if (
                    input.Blocks.Any(b =>
                        b.AssetId is long id
                        && foreign.Contains(id)
                        && !allowed.Contains((b.AssetId, b.Kind))
                    )
                )
                    throw Missing();
            }
        }
        foreach (var topicId in (input.TopicIds ?? []).Distinct())
            store.Add(version.AddTopic(topicId));
        var blocks = input
            .Blocks.Select(
                (b, i) =>
                    version.AddBlock(
                        i + 1,
                        b.Kind,
                        b.TextEn,
                        b.TextVi,
                        b.AssetId,
                        b.Required,
                        b.SenseId,
                        b.SoundId,
                        b.Unit,
                        b.StartMs,
                        b.EndMs,
                        b.Hint,
                        b.Explanation,
                        b.AcceptedAnswers
                    )
            )
            .ToList();
        foreach (var block in blocks)
            store.Add(block);
        await session.SaveAsync(ct);
        for (var i = 0; i < blocks.Count; i++)
        {
            var choices = input.Blocks[i].Choices ?? [];
            if (
                choices.Count > short.MaxValue
                || choices.Count(c => c.IsCorrect) > 1
            )
                throw new UseCaseException(
                    400,
                    "catalog.invalid_choices",
                    "Only one choice can be marked correct."
                );
            for (var j = 0; j < choices.Count; j++)
                store.Add(
                    blocks[i]
                        .AddChoice(
                            (short)(j + 1),
                            choices[j].Label,
                            choices[j].IsCorrect
                        )
                );
        }
    }

    private async Task<Lesson> LoadAsync(long lessonId, CancellationToken ct)
    {
        if (await store.ClassIdAsync(lessonId, ct) is long classId)
            await session.LockAsync($"class:{classId}", ct);
        await session.LockAsync($"lesson:{lessonId}", ct);
        return await store.LessonAsync(lessonId, ct) ?? throw Missing();
    }

    private async Task<LessonVersion> VersionAsync(
        long lessonId,
        long versionId,
        byte[] stamp,
        CancellationToken ct
    )
    {
        var version = await store.VersionAsync(lessonId, versionId, ct)
            ?? throw Missing();
        RequireCurrent(version.Stamp, stamp);
        return version;
    }

    private async Task RequireEditorAsync(
        Guid actor,
        Lesson lesson,
        bool publish,
        CancellationToken ct
    )
    {
        if (lesson.ClassId is not long id)
        {
            await session.RequireAsync(
                actor,
                publish ? "selfstudy.publish" : "selfstudy.edit",
                ct
            );
            return;
        }
        var classroom = await classes.FindAsync(id, ct) ?? throw Missing();
        var owner = classroom.TeacherId == actor;
        await session.RequireAsync(
            actor,
            (owner, publish) switch
            {
                (true, true) => "lesson.publish.own",
                (true, false) => "lesson.edit.own",
                (false, true) => "lesson.publish.all",
                _ => "lesson.edit.all",
            },
            ct
        );
        if (
            owner
            && (
                classroom.Gate is "Hidden" or "Archived"
                || lesson.Visibility == "Hidden"
            )
        )
            throw Missing();
        if (
            publish
            && classroom.EffectiveState(
                await classes.CurrentAsync(id, ct),
                await classes.TeacherActiveAsync(classroom.TeacherId, ct)
            )
                is not ("Open" or "Closed")
        )
            throw new UseCaseException(
                409,
                "class.not_approved",
                "Publishing requires an approved class and active teacher."
            );
    }

    private async Task CheckSectionAsync(Lesson lesson, CancellationToken ct)
    {
        if (
            lesson.SectionKey is Guid key
            && !await classes.SectionExistsAsync(lesson.ClassId!.Value, key, ct)
        )
            throw Missing();
    }
}
