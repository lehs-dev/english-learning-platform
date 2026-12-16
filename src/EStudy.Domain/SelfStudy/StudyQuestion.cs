namespace EStudy.Domain.SelfStudy;

public sealed record StudyQuestion(
    string Id,
    string Type,
    string Prompt,
    string[]? Options,
    string? Correct,
    string[]? Accepted,
    string? Audio,
    string? Reference,
    string? Translation,
    string? Explanation,
    int? Cue,
    bool Record,
    string? Word,
    string? Back,
    string? Ipa,
    bool Visible
);
