namespace EStudy.Application.Identity;

// Actor identity is deliberately absent from the command payload. A future HTTP
// adapter resolves a validated current session and MFA proof on the server.
public sealed record GovernedRoleResult(
    Guid RoleId,
    string Revision,
    bool Archived
);
