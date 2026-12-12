internal sealed record CreateCourseRequest(
    string Title,
    string Level,
    string? Summary = null,
    string? Objective = null,
    IReadOnlyList<string>? Topics = null,
    int PriceVnd = 0
);
