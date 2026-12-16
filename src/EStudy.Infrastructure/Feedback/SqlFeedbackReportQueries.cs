using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Feedback;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Feedback;

internal sealed class SqlFeedbackReportQueries(StudyDbContext db)
    : IFeedbackReportQueries
{
    public Task<LearningRelationship?> FindDisputeRelationshipAsync(
        Guid targetId,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    ) =>
        teacher
            ? TeacherAssignmentQueries
                .Consent(db)
                .SingleOrDefaultAsync(
                    relation =>
                        relation.Id == targetId
                        && relation.TeacherId == actorId,
                    ct
                )
            : db.Set<LearningRelationship>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    relation =>
                        relation.Id == targetId
                        && relation.LearnerId == actorId,
                    ct
                );

    public Task<Guid> ReadCourseIdAsync(Guid versionId, CancellationToken ct) =>
        db
            .CourseVersions.Where(version => version.Id == versionId)
            .Select(version => version.CourseId)
            .SingleAsync(ct);

    public Task<ReportPageSnapshot> ReadOwnReportsAsync(
        Guid reporterId,
        int page,
        int pageSize,
        CancellationToken ct
    ) =>
        ReadPageAsync(
            db.Set<ReportCase>()
                .AsNoTracking()
                .Where(report => report.ReporterId == reporterId),
            page,
            pageSize,
            ct
        );

    public Task<ReportPageSnapshot> ReadQueueAsync(
        Guid moderatorId,
        int page,
        int pageSize,
        ModerationStage? stage,
        CancellationToken ct
    )
    {
        var query = ReportScopeQuery
            .ForModerator(db, moderatorId)
            .AsNoTracking();
        if (stage.HasValue)
            query = query.Where(report => report.Stage == stage.Value);
        return ReadPageAsync(query, page, pageSize, ct);
    }

    public Task<ReportCase?> FindScopedAsync(
        Guid moderatorId,
        Guid reportId,
        CancellationToken ct
    ) =>
        ReportScopeQuery
            .ForModerator(db, moderatorId)
            .AsNoTracking()
            .SingleOrDefaultAsync(report => report.Id == reportId, ct);

    public Task<bool> IsScopedAsync(
        Guid moderatorId,
        Guid reportId,
        CancellationToken ct
    ) =>
        ReportScopeQuery
            .ForModerator(db, moderatorId)
            .AnyAsync(report => report.Id == reportId, ct);

    public async Task<IReadOnlyList<Guid>> ReadCandidateIdsAsync(
        Guid courseId,
        CancellationToken ct
    ) =>
        await db.Set<ReportModeratorScope>()
            .Where(scope => scope.CourseId == courseId)
            .OrderBy(scope => scope.ModeratorId)
            .Select(scope => scope.ModeratorId)
            .ToArrayAsync(ct);

    private static async Task<ReportPageSnapshot> ReadPageAsync(
        IQueryable<ReportCase> query,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(report => report.CreatedAt)
            .ThenBy(report => report.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(ct);
        return new(rows, total);
    }
}
