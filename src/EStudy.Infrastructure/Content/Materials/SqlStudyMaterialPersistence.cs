using EStudy.Application.Common;
using EStudy.Application.Content.Materials;
using EStudy.Domain.Common;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Content.Materials;

internal sealed class SqlStudyMaterialPersistence(StudyDbContext db)
    : IStudyMaterialPersistence
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public async Task<StudyMaterialState?> FindAsync(
        string id,
        CancellationToken ct
    ) =>
        StudyMaterialRowMapper.Capture(
            await db.Set<StudyMaterialRow>().FindAsync([id], ct)
        );

    public async Task<IReadOnlyList<string>> ReadOtherVocabularyTermsAsync(
        string id,
        CancellationToken ct
    )
    {
        var rows = await db.Set<StudyMaterialRow>()
            .AsNoTracking()
            .Where(row => row.Module == "Vocabulary" && row.Id != id)
            .Select(row => new { row.Draft, row.Published })
            .ToArrayAsync(ct);
        return rows.SelectMany(row => new[] { row.Draft, row.Published })
            .Select(StudyMaterialContentCodec.Decode)
            .Select(content => content?.Word?.Term)
            .OfType<string>()
            .ToArray();
    }

    public async Task SaveAsync(
        StudyMaterialState state,
        StudyMaterialAudit audit,
        CancellationToken ct
    )
    {
        var row = await db.Set<StudyMaterialRow>().FindAsync([state.Id], ct);
        if (row is null)
        {
            row = new() { Id = state.Id, Module = state.Module };
            db.Add(row);
        }
        StudyMaterialRowMapper.Apply(state, row);
        var action = audit.Change switch
        {
            StudyMaterialChange.DraftSaved => "draft_saved",
            StudyMaterialChange.Published => "published",
            StudyMaterialChange.Archived => "archived",
            _ => throw new ArgumentOutOfRangeException(nameof(audit)),
        };
        db.Add(
            new GovernanceAuditLog(
                audit.ActorId,
                "academic.material." + action,
                "AcademicMaterial",
                StableIdentifier.Create("academic-material:" + state.Id),
                state.UpdatedAt,
                state.Revision,
                new
                {
                    materialId = state.Id,
                    state.Module,
                    title = audit.Title,
                    version = state.Version,
                }
            )
        );
        await db.SaveChangesAsync(ct);
    }
}
