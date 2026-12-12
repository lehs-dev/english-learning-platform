namespace EStudy.Application.SelfStudy.Catalog;

public sealed record VocabularySense(
    string? Id,
    string Vi,
    string? Type,
    string? Example,
    string? Trans,
    string? Level = null,
    string? Context = null,
    string? IpaUS = null
);
