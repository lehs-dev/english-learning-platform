using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

public static class ModerationReason
{
    public static string Require(Guid actorId, Guid requestId, string? reason)
    {
        if (
            actorId == Guid.Empty
            || requestId == Guid.Empty
            || string.IsNullOrWhiteSpace(reason)
            || reason.Trim().Length > 1000
        )
            throw new DomainException(
                "engagement.invalid_moderation",
                "Actor, request identity and a reason of at most 1000 characters are required."
            );
        return reason.Trim();
    }
}
