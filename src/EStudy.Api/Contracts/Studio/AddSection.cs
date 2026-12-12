internal sealed record AddSection(
    Guid Revision,
    string Title,
    string? Objective = null
);
