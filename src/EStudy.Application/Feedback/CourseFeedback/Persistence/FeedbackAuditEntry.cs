using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

public sealed record FeedbackAuditEntry(
    Guid ActorId,
    string Action,
    string TargetType,
    Guid TargetId,
    DateTimeOffset OccurredAt,
    Guid Revision,
    object Details
);
