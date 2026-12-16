using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed class CourseAvailabilityService(
    ICoursePublications publications,
    ICourseRepository versions,
    ICourseTakedownStore store,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IPrivilegedContentTransaction security
)
{
    private const int PageSize = 20;

    public async Task<PublishedVersionPage> ListAsync(
        Actor actor,
        int page,
        string? search,
        CancellationToken ct
    )
    {
        RequireGrant(actor);
        if (page is < 1 or > 1000)
            throw new UseCaseException(
                400,
                "content.invalid_page",
                "Choose a page from 1 to 1,000."
            );
        search = search?.Trim();
        if (search?.Length > 160)
            throw new UseCaseException(
                400,
                "content.invalid_search",
                "Tìm kiếm tối đa 160 ký tự."
            );
        var rows = await store.ReadPublishedAsync(
            search,
            (page - 1) * PageSize,
            PageSize + 1,
            ct
        );
        return new(
            actor.Id,
            rows.Take(PageSize).ToArray(),
            page,
            rows.Count > PageSize,
            actor.Has(Permissions.Publish)
        );
    }

    public Task<TakedownResult> TakeDownAsync(
        Actor actor,
        Guid versionId,
        TakedownInput input,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Unpublish,
            current => TakeDownCoreAsync(current, versionId, input, ct),
            ct
        );

    public Task RestoreAsync(
        Actor actor,
        Guid versionId,
        RestorationInput input,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Unpublish,
            async current =>
            {
                RequireGrant(current);
                if (!current.Has(Permissions.Publish))
                    throw new UseCaseException(
                        403,
                        "access.denied",
                        "Permission denied."
                    );
                if (input.ExpectedAccountId != current.Id)
                    throw new UseCaseException(
                        409,
                        "content.account_changed",
                        "Account changed. Reload and retry."
                    );
                string reason;
                try
                {
                    reason = CourseVersionAccessBlock.NormalizeReason(
                        input.Reason
                    );
                }
                catch (DomainException ex)
                {
                    throw new UseCaseException(400, ex.Code, ex.Message);
                }

                var courseId = await publications.FindCourseIdAsync(
                    versionId,
                    ct
                ) ?? throw CourseVersionAccess.Denied();
                return await publications.InTransactionAsync(
                    courseId,
                    PublicationLock.Exclusive,
                    async () =>
                    {
                        var block = await store.FindBlockAsync(versionId, ct);
                        var active = await publications.FindActiveAsync(
                            courseId,
                            ct
                        );
                        if (
                            block is null
                            || block.Id != input.BlockId
                            || active?.Window.CourseVersionId != versionId
                        )
                            throw new UseCaseException(
                                409,
                                "content.restore_conflict",
                                "Chỉ có thể khôi phục phiên bản hiện hành đang bị ẩn."
                            );
                        var version = await versions.FindAsync(versionId, ct)
                            ?? throw CourseVersionAccess.Denied();
                        await versions.RequireReadyMediaAsync(version, ct);
                        try
                        {
                            version.RestoreAccess(
                                input.Revision,
                                Guid.NewGuid(),
                                current.Id
                            );
                        }
                        catch (DomainException ex)
                        {
                            throw new UseCaseException(
                                409,
                                ex.Code,
                                ex.Message
                            );
                        }
                        store.RemoveWithAudit(
                            block,
                            current.Id,
                            clock.GetUtcNow(),
                            reason
                        );
                        await unitOfWork.CommitAsync(ct);
                        return true;
                    },
                    ct
                );
            },
            ct
        );

    private async Task<TakedownResult> TakeDownCoreAsync(
        Actor actor,
        Guid versionId,
        TakedownInput input,
        CancellationToken ct
    )
    {
        RequireGrant(actor);
        if (input.ExpectedAccountId != actor.Id)
            throw new UseCaseException(
                409,
                "content.account_changed",
                "Account changed. Reload and retry."
            );
        var key = input.RequestKey?.Trim();
        if (
            input.Revision == Guid.Empty
            || key is not { Length: > 0 and <= 64 }
        )
            throw new UseCaseException(
                400,
                "content.invalid_takedown",
                "A version revision and request key are required."
            );
        string reason;
        try
        {
            reason = CourseVersionAccessBlock.NormalizeReason(input.Reason);
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(400, ex.Code, ex.Message);
        }

        var courseId = await publications.FindCourseIdAsync(versionId, ct)
            ?? throw CourseVersionAccess.Denied();
        return await publications.InTransactionAsync(
            courseId,
            PublicationLock.Exclusive,
            async () =>
            {
                var recorded = await store.FindBlockAsync(versionId, ct);
                if (recorded is not null)
                {
                    if (
                        recorded.IsReplay(actor.Id, input.Revision, key, reason)
                    )
                        return new TakedownResult(
                            versionId,
                            recorded.BlockedAt
                        );
                    throw new UseCaseException(
                        409,
                        "content.takedown_conflict",
                        "This version already has an emergency block."
                    );
                }
                var version = await versions.FindAsync(versionId, ct)
                    ?? throw CourseVersionAccess.Denied();
                CourseVersionAccessBlock block;
                try
                {
                    block = CourseVersionAccessBlock.TakeDown(
                        Guid.NewGuid(),
                        version,
                        input.Revision,
                        actor.Id,
                        key,
                        reason,
                        clock.GetUtcNow()
                    );
                }
                catch (DomainException ex)
                {
                    throw new UseCaseException(409, ex.Code, ex.Message);
                }
                store.AddWithAudit(block);
                await unitOfWork.CommitAsync(ct);
                return new TakedownResult(versionId, block.BlockedAt);
            },
            ct
        );
    }

    private static void RequireGrant(Actor actor)
    {
        if (
            !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.Unpublish)
        )
            throw new UseCaseException(
                403,
                "access.denied",
                "Permission denied."
            );
    }
}
