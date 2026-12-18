using EStudy.Application.Identity;

namespace EStudy.Application.Identity.V2;

public sealed record V2RegistrationResult(
    Guid UserId,
    EmailConfirmation Confirmation
);
