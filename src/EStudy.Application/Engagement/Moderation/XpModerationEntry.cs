using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed record XpModerationEntry(
    Guid Id,
    Guid LearnerId,
    XpGrantKind Kind,
    int Delta,
    DateTimeOffset OccurredAt,
    Guid? OriginalGrantId = null,
    Guid? ModeratedBy = null,
    Guid? ModerationRequestId = null,
    string? ModerationReason = null
);
