using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Learning;
using static EStudy.Application.Learning.TeacherGuidanceErrors;

namespace EStudy.Application.Learning;

public sealed class TeacherOfferingService(
    ITeacherOfferingStore offerings,
    ITeacherGuidanceUnitOfWork changes,
    ITeacherGuidanceIdentity identity,
    TeacherGuidanceAccess access,
    TimeProvider clock
)
{
    public async Task<GuidedPage<PublicOffering>> PublicOfferingsAsync(
        Guid profileId,
        int page,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        if (!await offerings.VisibleProfileExistsAsync(profileId, ct))
            throw Missing();
        var result = await offerings.ReadPublicPageAsync(profileId, page, ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<GuidedPage<OfferingView>> OwnOfferingsAsync(
        int page,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = await access.RequireTeacherAsync(
            Permissions.ManageOwnTeacherOffering,
            ct
        );
        var result = await offerings.ReadOwnPageAsync(actor.Id, page, ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<OfferingView> SaveOfferingAsync(
        Guid? id,
        OfferingInput request,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = await access.RequireTeacherAsync(
            Permissions.ManageOwnTeacherOffering,
            ct
        );
        ExpectAccount(actor.Id, request.ExpectedAccountId);
        await changes.AcquirePublicationAsync(
            request.CourseId,
            PublicationLock.Shared,
            ct
        );
        if (
            !await offerings.CanGuideCourseAsync(actor.Id, request.CourseId, ct)
        )
            throw Missing();
        if (
            request.Open
            && (
                !await offerings.HasCurrentVersionAsync(request.CourseId, ct)
                || !await offerings.HasVisibleTeacherProfileAsync(actor.Id, ct)
                || !await identity.IsEligibleTeacherAsync(
                    actor.Id,
                    Permissions.ManageOwnTeacherRelationships,
                    ct
                )
            )
        )
            throw Conflict("guided.offering_unavailable");
        TeacherOffering offering;
        if (id.HasValue)
        {
            offering = await offerings.FindOwnedAsync(
                id.Value,
                actor.Id,
                request.CourseId,
                ct
            ) ?? throw Missing();
            Change(() =>
                offering.Change(
                    request.ExpectedRevision!.Value,
                    Guid.NewGuid(),
                    request.Capacity,
                    request.Open
                )
            );
        }
        else
        {
            if (await offerings.ExistsAsync(actor.Id, request.CourseId, ct))
                throw Conflict();
            offering = new(
                Guid.NewGuid(),
                actor.Id,
                request.CourseId,
                Guid.NewGuid(),
                request.Capacity,
                request.Open,
                clock.GetUtcNow()
            );
            offerings.Add(offering);
        }
        changes.AddAudit(
            actor.Id,
            id.HasValue
                ? "teachers.offering.update"
                : "teachers.offering.create",
            "TeacherOffering",
            offering.Id,
            offering.Revision,
            new
            {
                revision = offering.Revision,
                open = offering.IsOpen,
                capacity = offering.Capacity,
            },
            clock.GetUtcNow()
        );
        if (!await changes.TrySaveAsync(ct))
            throw Conflict();
        var result = await offerings.ReadViewAsync(offering.Id, ct);
        await transaction.CommitAsync(ct);
        return result;
    }
}
