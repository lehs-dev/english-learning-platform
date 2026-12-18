using EStudy.Application.Learning.Knowledge;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Learning.Knowledge;

internal sealed class KnowledgeStore(PlatformDbContext db) : IKnowledgeStore
{
    public Task<List<KnowledgeSource>> SourcesAsync(
        string term,
        string kind,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<KnowledgeSource>(
                $"""
                SELECT s.Id,'Sense' Kind,CONCAT(e.Headword,' (',e.PartOfSpeech,') · ',s.MeaningVi) Label
                FROM lex.Senses s JOIN lex.Entries e ON s.EntryId=e.Id
                WHERE {kind}='Sense' AND e.State='Live' AND (CHARINDEX({term},e.Headword)>0 OR CHARINDEX({term},s.MeaningVi)>0)
                AND NOT EXISTS (SELECT 1 FROM catalog.KnowledgeUnits u WHERE u.SenseId=s.Id)
                UNION ALL
                SELECT s.Id,'Sound',CONCAT(s.Symbol,' · ',s.Accent,' · ',s.Category) FROM lex.Sounds s
                WHERE {kind}='Sound' AND CHARINDEX({term},s.Symbol)>0 AND NOT EXISTS (SELECT 1 FROM catalog.KnowledgeUnits u WHERE u.SoundId=s.Id)
                ORDER BY Label,Id
                """
            )
            .ToListAsync(ct);

    public Task<List<KnowledgeUnit>> UnitsAsync(CancellationToken ct) =>
        db
            .Database.SqlQueryRaw<KnowledgeUnit>(
                """
                SELECT u.Id,u.Label,u.Kind,p.PrerequisiteId,COUNT(DISTINCT a.LessonId) Lessons,
                COUNT(DISTINCT CASE WHEN k.Relation='Target' AND b.Kind IN ('Quiz','Typing','Translation') AND k.Mode<>'Read' THEN a.LessonId END) Assessable
                FROM catalog.KnowledgeUnits u LEFT JOIN catalog.KnowledgePrerequisites p ON u.Id=p.UnitId
                LEFT JOIN catalog.BlockKnowledge k ON k.UnitId=u.Id LEFT JOIN catalog.Blocks b ON b.Id=k.BlockId
                LEFT JOIN catalog.vAvailableLessons a ON a.VersionId=k.VersionId
                GROUP BY u.Id,u.Label,u.Kind,p.PrerequisiteId ORDER BY u.Label,u.Id
                """
            )
            .ToListAsync(ct);

    public Task<bool> SourceValidAsync(
        string kind,
        long? source,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<int>(
                $"""
                SELECT 1 AS Value WHERE ({kind}='Sound' AND EXISTS(SELECT 1 FROM lex.Sounds WHERE Id={source})) OR
                ({kind}='Sense' AND EXISTS(SELECT 1 FROM lex.Senses s JOIN lex.Entries e ON s.EntryId=e.Id WHERE s.Id={source} AND e.State='Live')) OR
                ({kind} IN ('Phrase','Grammar') AND {source} IS NULL)
                """
            )
            .AnyAsync(ct);

    public async Task<long> InsertAsync(
        string kind,
        string label,
        long? source,
        long? requires,
        CancellationToken ct
    )
    {
        long? sense = kind == "Sense" ? source : null,
            sound = kind == "Sound" ? source : null;
        var id = (
            await db
                .Database.SqlQuery<long>(
                    $"INSERT catalog.KnowledgeUnits(Kind,Label,SenseId,SoundId) OUTPUT inserted.Id AS Value VALUES({kind},{label},{sense},{sound})"
                )
                .ToListAsync(ct)
        ).Single();
        if (requires.HasValue)
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT catalog.KnowledgePrerequisites VALUES({id},{requires})",
                ct
            );
        return id;
    }

    public Task<List<KnowledgeLink>> LinksAsync(
        long version,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<KnowledgeLink>(
                $"""
                SELECT k.BlockId,b.SortNo Position,k.UnitId,k.Mode,k.Relation,k.ErrorPattern FROM catalog.BlockKnowledge k
                JOIN catalog.Blocks b ON b.Id=k.BlockId WHERE k.VersionId={version} ORDER BY b.SortNo,k.UnitId
                """
            )
            .ToListAsync(ct);

    public async Task<byte[]> SaveAsync(
        long version,
        KnowledgeLink link,
        CancellationToken ct
    )
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE catalog.BlockKnowledge WHERE BlockId={link.BlockId} AND Mode={link.Mode} AND UnitId={link.UnitId}",
            ct
        );
        if (link.Relation != "Remove")
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT catalog.BlockKnowledge(BlockId,VersionId,UnitId,Mode,Relation,ErrorPattern) VALUES({link.BlockId},{version},{link.UnitId},{link.Mode},{link.Relation},{link.ErrorPattern})",
                ct
            );
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE catalog.LessonVersions SET Title=Title WHERE Id={version} AND State='Draft'",
            ct
        );
        return await db
            .Database.SqlQuery<byte[]>(
                $"SELECT Stamp AS Value FROM catalog.LessonVersions WHERE Id={version}"
            )
            .SingleAsync(ct);
    }
}
