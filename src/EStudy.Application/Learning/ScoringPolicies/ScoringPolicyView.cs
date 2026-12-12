namespace EStudy.Application.Learning;

public sealed record ScoringPolicyView(
    Guid Id,
    int VersionNumber,
    string PolicyType,
    int SchemaVersion,
    ScoringPolicyConfig Config,
    string Status,
    Guid Revision,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? EffectiveAt,
    DateTimeOffset? RetiredAt
);
