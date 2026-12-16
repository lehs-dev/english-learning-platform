using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Content.EditorialReview;

public sealed class EditorialAssignmentService(
    IEditorialAssignmentPersistence persistence,
    ICourseRepository courses,
    ICoursePublications publications,
    IPrivilegedContentTransaction security,
    IIdentityAccess identity,
    TimeProvider clock
) : IEditorialAssignments
{
    public Task<Guid> AssignAsync(
        Actor actor,
        Guid versionId,
        AssignEditorialReviewerRequest input,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Review,
            async current =>
            {
                if (
                    current.AccountKind != "Admin"
                    || !current.Has(Permissions.AdminAccess)
                )
                    throw Denied();
                var reason = input.Reason?.Trim();
                if (reason is not { Length: >= 1 and <= 500 })
                    throw EditorialAssignmentErrors.Invalid(
                        "Ghi lý do phân công từ 1 đến 500 ký tự."
                    );
                var courseId = await publications.FindCourseIdAsync(
                    versionId,
                    ct
                ) ?? throw EditorialAssignmentErrors.Missing();
                return await publications.InTransactionAsync(
                    courseId,
                    PublicationLock.Exclusive,
                    async () =>
                    {
                        var version = await courses.FindAsync(versionId, ct)
                            ?? throw EditorialAssignmentErrors.Missing();
                        var round = version.ReviewRequests.SingleOrDefault(
                            row => row.Id == input.ReviewRequestId
                        );
                        if (
                            version.Revision != input.CourseRevision
                            || version.Status != PublicationStatus.InReview
                            || round
                                is not { Status: EditorialReviewStatus.Open }
                            || round.AssignmentRevision
                                != input.AssignmentRevision
                        )
                            throw Stale();
                        if (
                            !current.Has(Permissions.AssignRoles)
                            && (
                                input.ReviewerId != current.Id
                                || round.AssignedReviewerId.HasValue
                            )
                        )
                            throw Denied();
                        var reviewer = await identity.GetActorAsync(
                            input.ReviewerId,
                            ct
                        );
                        if (
                            reviewer?.AccountKind != "Admin"
                            || !reviewer.Has(Permissions.AdminAccess)
                            || !reviewer.Has(Permissions.Review)
                            || !version.IsIndependent(reviewer.Id)
                            || (
                                await courses.FindLinkedAccountAsync(
                                    reviewer.Id,
                                    ct
                                )
                                    is Guid linked
                                && !version.IsIndependent(linked)
                            )
                        )
                            throw Denied();
                        var previous = round.AssignedReviewerId;
                        if (previous == reviewer.Id)
                            throw Stale();
                        var revision = Guid.NewGuid();
                        round.Assign(
                            reviewer.Id,
                            input.AssignmentRevision,
                            revision
                        );
                        var audit = new EditorialAssignmentAudit(
                            current.Id,
                            versionId,
                            clock.GetUtcNow(),
                            revision,
                            reason,
                            round.Id,
                            previous,
                            reviewer.Id
                        );
                        if (!await persistence.TryCommitAsync(audit, ct))
                            throw Stale();
                        return revision;
                    },
                    ct
                );
            },
            ct
        );

    private static UseCaseException Stale() =>
        new(
            409,
            "content.stale_revision",
            "Tải lại bản gửi duyệt trước khi phân công."
        );

    private static UseCaseException Denied() =>
        new(
            403,
            "content.review_assignment_forbidden",
            "Không đủ quyền phân công hoặc người được chọn không đủ quyền duyệt."
        );
}
