using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

using static FeedbackResponseMapper;
using static FeedbackRules;

public sealed class ReportIntakeService(
    IReportRepository reports,
    IFeedbackReportQueries queries,
    FeedbackAccess access,
    IFeedbackUnitOfWork unitOfWork,
    TimeProvider clock
)
{
    private const int PageSize = 20;

    public async Task<ReportReceipt> ReportAsync(
        Guid targetId,
        bool dispute,
        ReportInput input,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await access.ActorAsync(dispute, ct);
        Expect(actor.Id, input.ExpectedAccountId, input.RequestKey);
        Guid courseId,
            versionId;
        Guid? relationshipId = null;
        if (dispute)
        {
            var relation = await queries.FindDisputeRelationshipAsync(
                targetId,
                actor.Id,
                actor.AccountKind == "Teacher",
                ct
            );
            if (relation is null)
                throw Missing();
            await unitOfWork.AcquireStudyDayAsync(relation.LearnerId, ct);
            versionId = relation.CourseVersionId;
            relationshipId = relation.Id;
            courseId = await queries.ReadCourseIdAsync(versionId, ct);
            await unitOfWork.AcquirePublicationAsync(
                courseId,
                PublicationLock.Shared,
                ct
            );
        }
        else
        {
            versionId = targetId;
            await unitOfWork.AcquireStudyDayAsync(actor.Id, ct);
            courseId = await access.LockVisibleAsync(versionId, ct);
        }
        var payload = ReportIntakePayload.CreateForCourse(
            courseId,
            input.RequestKey,
            input.Reason
        );
        var hash = dispute
            ? Hash(
                new
                {
                    courseId,
                    relationshipId,
                    payload.Reason,
                }
            )
            : payload.PayloadHash;
        var replay = await reports.FindReplayAsync(
            actor.Id,
            input.RequestKey,
            ct
        );
        if (replay is not null)
        {
            if (
                replay.PayloadHash != hash
                || replay.CourseId != courseId
                || replay.RelationshipId != relationshipId
            )
                throw Conflict();
            await tx.CommitAsync(ct);
            return Receipt(replay);
        }
        var now = clock.GetUtcNow();
        if (
            await reports.CountRecentAsync(actor.Id, now.AddMinutes(-10), ct)
            >= 5
        )
            throw Limited();
        var report = new ReportCase(
            Guid.NewGuid(),
            actor.Id,
            courseId,
            versionId,
            relationshipId,
            input.RequestKey,
            hash,
            payload.Reason,
            now
        );
        reports.Add(report);
        unitOfWork.AddAudit(
            new(
                actor.Id,
                "reports.intake",
                "Report",
                report.Id,
                now,
                report.Revision,
                new
                {
                    courseId,
                    kind = report.Kind.ToString(),
                    relationshipId,
                }
            )
        );
        await unitOfWork.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Receipt(report);
    }

    public async Task<OwnReports> OwnReportsAsync(
        int page,
        CancellationToken ct
    )
    {
        Page(page);
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await access.ActorAsync(true, ct);
        var result = await queries.ReadOwnReportsAsync(
            actor.Id,
            page,
            PageSize,
            ct
        );
        await tx.CommitAsync(ct);
        return new(
            result.Items.Select(Receipt).ToArray(),
            result.Total,
            page,
            PageSize
        );
    }
}
