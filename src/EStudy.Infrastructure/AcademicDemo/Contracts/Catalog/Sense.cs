namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record Sense(
    string? Id,
    string Vi,
    string? Type,
    string? Example,
    string? Trans,
    string? Level = null,
    string? Context = null,
    string? IpaUS = null
);
