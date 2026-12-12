using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Media;

namespace EStudy.Application.Media;

// Reusable preconditions, not a complete entitlement decision. the application media services
// checks current rows, authoring scope, approved bytes and revision under its
// governance/publication transaction; this guard alone does not authorize playback.
public static class MediaAccess
{
    public static void RequireOwnerRead(Actor actor, MediaAsset? asset)
    {
        if (!actor.Has(Permissions.Create))
            throw new UseCaseException(
                403,
                "access.denied",
                "Permission denied."
            );
        if (asset is null || asset.OwnerId != actor.Id)
            throw new UseCaseException(
                404,
                "media.not_found",
                "Media not found."
            );
        if (asset.Status != MediaStatus.Ready)
            throw new UseCaseException(
                409,
                "media.not_ready",
                "Media is not ready."
            );
    }

    public static void RequireAttach(
        Actor actor,
        CourseVersion? course,
        Guid blockId,
        Guid expectedRevision,
        MediaAsset? asset
    )
    {
        RequireOwnerRead(actor, asset);
        if (
            course is null
            || course.AuthorId != actor.Id
            || !course
                .Lessons.SelectMany(l => l.Blocks)
                .Any(b => b.Id == blockId)
        )
            throw new UseCaseException(
                404,
                "content.not_found",
                "Content not found."
            );
        if (
            course.Status
            is not (
                PublicationStatus.Draft
                or PublicationStatus.ChangesRequested
            )
        )
            throw new UseCaseException(
                409,
                "content.version_locked",
                "Version is locked."
            );
        if (course.Revision != expectedRevision)
            throw new UseCaseException(
                409,
                "content.stale_revision",
                "Refresh the course and retry."
            );
    }
}
