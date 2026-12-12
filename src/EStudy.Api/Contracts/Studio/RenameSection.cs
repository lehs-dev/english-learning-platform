internal sealed record RenameSection(
    Guid Revision,
    string Title,
    string? Objective = null
);
