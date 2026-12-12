namespace EStudy.Application.SelfStudy.Profiles;

public sealed record ChangeLearnerAvatarRequest(
    Guid ExpectedAccountId,
    Guid? ExpectedRevision
);
