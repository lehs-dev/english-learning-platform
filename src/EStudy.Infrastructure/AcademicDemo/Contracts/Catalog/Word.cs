namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record Word(
    string Id,
    string En,
    string Vi,
    string? Ipa,
    string? IpaUS,
    string? Type,
    string? Example,
    string? Trans,
    string? Topic,
    string? Level,
    string? Collocation,
    string[]? Forms,
    string[]? Synonyms,
    Sense[]? Senses,
    bool Oxford3,
    bool Oxford5,
    Guid? EntryId = null,
    string? Source = null,
    string? Attribution = null,
    string[]? Levels = null
);
