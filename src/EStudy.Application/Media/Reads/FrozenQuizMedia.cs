namespace EStudy.Application.Media;

public sealed record FrozenQuizMedia(
    string Payload,
    string? AnswerJson,
    string SchemaVersion
);
