internal sealed record RenameCourseSectionRequest(
    Guid Revision,
    string Title,
    string? Objective = null
);
