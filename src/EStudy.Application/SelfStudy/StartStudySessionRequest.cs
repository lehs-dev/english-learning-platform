using EStudy.Application.SelfStudy;

namespace EStudy.Application.SelfStudy;

public sealed record StartStudySessionRequest(
    string ActivityId,
    string Mode,
    string? Intent,
    bool? Resume,
    Guid? RetrySessionId,
    string[]? WordIds
);
