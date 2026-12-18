namespace EStudy.Application.Identity.V2;

public sealed record GoogleProof(
    string Subject,
    string Email,
    bool Verified,
    Guid? Existing
);
