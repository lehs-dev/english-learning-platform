namespace EStudy.Application.Catalog;

public sealed record ImportedWord(
    long Batch,
    string Collection,
    long Id,
    string Label,
    string Part,
    string Level,
    long? WordId,
    string State,
    string Topics,
    string? Source,
    byte[] Stamp
);
