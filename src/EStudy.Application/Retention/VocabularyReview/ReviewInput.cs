namespace EStudy.Application.Retention;

public sealed record ReviewInput(
    string? Rating,
    string? RequestKey,
    Guid ExpectedRevision
);
