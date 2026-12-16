using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record ScoringPolicyAudit(
    Guid ActorId,
    string Operation,
    ScoringPolicyVersion Policy,
    DateTimeOffset At,
    Guid? PreviousRevision,
    Guid? PreviousActiveId,
    string Reason
);
