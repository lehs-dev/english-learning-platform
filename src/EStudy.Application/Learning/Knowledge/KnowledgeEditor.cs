using EStudy.Application.Catalog;
using EStudy.Application.Common;

namespace EStudy.Application.Learning.Knowledge;

public sealed class KnowledgeEditor(
    IKnowledgeStore store,
    ILessonStore lessons,
    IPlatformSession session,
    TimeProvider clock
)
{
    private static UseCaseException Invalid() =>
        new(422, "validation.failed", "Check knowledge and exercise.");

    public async Task<long> CreateAsync(
        Guid actor,
        string label,
        string kind,
        long? source,
        long? requires,
        CancellationToken ct
    )
    {
        await session.LockAsync("catalog:knowledge", ct);
        var units = await store.UnitsAsync(ct);
        if (
            label.Trim().Length is 0 or > 180
            || requires != null && !units.Any(x => x.Id == requires)
            || !await store.SourceValidAsync(kind, source, ct)
        )
            throw Invalid();
        var id = await store.InsertAsync(
            kind,
            label.Trim(),
            source,
            requires,
            ct
        );
        session.Audit(
            actor,
            "knowledge.create",
            "Knowledge",
            id.ToString(),
            null,
            clock.GetUtcNow().UtcDateTime
        );
        await session.SaveAsync(ct);
        return id;
    }

    public async Task<List<KnowledgeLink>> ReadAsync(
        long lesson,
        long version,
        CancellationToken ct
    )
    {
        if (
            (await lessons.LessonAsync(lesson, ct))?.ClassId != null
            || await lessons.VersionAsync(lesson, version, ct) == null
        )
            throw Invalid();
        return await store.LinksAsync(version, ct);
    }

    public async Task<byte[]> BindAsync(
        Guid actor,
        long lesson,
        long version,
        byte[] stamp,
        KnowledgeLink input,
        CancellationToken ct
    )
    {
        await session.LockAsync($"lesson:{lesson}", ct);
        var links = await ReadAsync(lesson, version, ct);
        var v = await lessons.VersionAsync(lesson, version, ct);
        if (v?.State != "Draft")
            throw Invalid();
        PlatformConcurrency.Check(v.Stamp, stamp);
        var block = (await lessons.PartsAsync(version, ct))
            .SingleOrDefault(x => x.Block.SortNo == input.Position)
            ?.Block
            ?? throw Invalid();
        if (
            !(await store.UnitsAsync(ct)).Any(u => u.Id == input.UnitId)
            || input.ErrorPattern?.Length > 500
        )
            throw Invalid();
        if (
            input.Relation == "Target"
            && links.Any(x =>
                x.Position == input.Position
                && x.Mode == input.Mode
                && x.Relation == "Target"
                && x.UnitId != input.UnitId
            )
        )
            throw new UseCaseException(
                409,
                "knowledge.target",
                "Remove the current target before replacing it."
            );
        var valid = block.Kind switch
        {
            "Typing" => input.Mode == "Typing"
                || input.Mode is "Dictation" or "Shadowing"
                    && block.AssetId != null,
            "Translation" => input.Mode is "ViEn" or "EnVi" or "Read",
            "Quiz" => input.Mode is "Quiz" or "Standard",
            "Card" => input.Mode is "Flashcards" or "Deep",
            "Sound" or "Audio" => input.Mode
                is "ListenSpeak"
                    or "Shadowing"
                    or "Standard",
            _ => input.Mode is "Standard" or "Read",
        };
        if (!valid)
            throw Invalid();
        var result = await store.SaveAsync(
            version,
            input with
            {
                BlockId = block.Id,
            },
            ct
        );
        session.Audit(
            actor,
            "knowledge.bind",
            "LessonVersion",
            version.ToString(),
            null,
            clock.GetUtcNow().UtcDateTime
        );
        await session.SaveAsync(ct);
        return result;
    }
}
