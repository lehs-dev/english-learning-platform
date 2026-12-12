namespace EStudy.Application.Identity;

public sealed record AdminMfaFactorState(
    Guid UserId,
    string ProtectedSecret,
    long LastAcceptedStep
);
