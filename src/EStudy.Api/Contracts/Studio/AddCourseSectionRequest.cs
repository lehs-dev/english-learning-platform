internal sealed record AddCourseSectionRequest(
    Guid Revision,
    string Title,
    string? Objective = null
);
