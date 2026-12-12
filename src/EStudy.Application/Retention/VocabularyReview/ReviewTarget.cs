using EStudy.Domain.Retention;

namespace EStudy.Application.Retention;

public sealed record ReviewTarget(
    Guid Id,
    Guid Revision,
    ReviewSchedule Schedule,
    bool IsSuspended
);
