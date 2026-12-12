namespace EStudy.Application.Learning;

public sealed record ScoringOverrideCommand(
    Guid AccountId,
    Guid Revision,
    decimal? Threshold
);
