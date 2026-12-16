namespace EStudy.Application.Learning;

public sealed record SessionModeSettingsDto(
    int IdleTimeoutSeconds,
    string AttemptSelection
);
