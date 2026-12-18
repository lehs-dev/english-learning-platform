using EStudy.Domain.Learning.Attempts;
using EStudy.Domain.Learning.Knowledge;

namespace EStudy.Application.Learning.Knowledge;

public sealed class LearningRecord(
    IKnowledgeStore catalog,
    IEvidenceStore evidence
)
{
    public async Task ReviewedAsync(
        Guid owner,
        long review,
        string rating,
        DateTime utc,
        CancellationToken ct
    )
    {
        if (await evidence.ReviewUnitAsync(review, ct) is not long unit)
            return;
        await evidence.AppendAsync(
            owner,
            unit,
            "Review",
            rating,
            utc,
            DateOnly.FromDateTime(utc.AddHours(7)),
            null,
            null,
            null,
            review,
            ct
        );
        await RebuildAsync(owner, unit, "Review", ct);
    }

    public async Task CompletedAsync(
        LearningAttempt a,
        AttemptMaterial material,
        IReadOnlyCollection<BlockResult> results,
        DateTime utc,
        CancellationToken ct
    )
    {
        if (!a.IsSelfStudy || a.State != "Completed")
            return;
        var links = await catalog.LinksAsync(a.VersionId, ct);
        foreach (
            var link in links
                .Where(x => x.Mode == a.Mode)
                .OrderBy(x => x.UnitId)
        )
        {
            var r = results.FirstOrDefault(x => x.BlockId == link.BlockId);
            if (r?.DoneAt == null)
                continue;
            var b = material.Block(link.BlockId);
            var skill = EvidenceRule.Skill(a.Mode, b.Kind);
            var outcome = EvidenceRule.Outcome(
                link.Relation,
                link.ErrorPattern,
                a,
                b,
                r
            );
            await evidence.AppendAsync(
                a.LearnerId,
                link.UnitId,
                skill,
                outcome,
                utc,
                DateOnly.FromDateTime(utc.AddHours(7)),
                a.Id,
                a.VersionId,
                b.BlockId,
                null,
                ct
            );
            await RebuildAsync(a.LearnerId, link.UnitId, skill, ct);
        }
    }

    public async Task RebuildAsync(
        Guid owner,
        long unit,
        string skill,
        CancellationToken ct
    )
    {
        var facts = await evidence.HistoryAsync(owner, unit, skill, ct);
        if (facts.Count > 0)
            await evidence.StoreAsync(
                owner,
                unit,
                skill,
                KnowledgeProgress.From(facts),
                ct
            );
    }
}
