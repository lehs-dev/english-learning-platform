namespace EStudy.Application.Common;

public sealed record DeviceLease(
    Guid Browser,
    Guid LeaseId,
    DateTime ExpiresAt
);
