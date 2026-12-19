namespace EStudy.Application.Catalog;

public sealed record ImportLine(
    string Label,
    string Part,
    string Level,
    string SourceNumber,
    string IpaUs,
    string MeaningVi,
    string ExampleEn,
    string ExampleVi,
    string Note,
    string OriginalPart
);
