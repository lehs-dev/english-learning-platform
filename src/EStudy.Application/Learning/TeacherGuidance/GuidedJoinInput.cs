namespace EStudy.Application.Learning;

public sealed record GuidedJoinInput(
    Guid ExpectedAccountId,
    Guid ExpectedCourseVersionId,
    Guid ExpectedOfferingRevision,
    Guid RequestId,
    bool Consent,
    string? SharingPolicyVersion,
    string? Alias,
    Guid? PreviousRelationshipId = null,
    Guid? ExpectedPreviousRevision = null
);
