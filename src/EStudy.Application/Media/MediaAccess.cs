using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Media;

namespace EStudy.Application.Media;

// Playback and attachment services also check scope and revision under their locks.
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
}
