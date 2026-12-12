namespace EStudy.Application.Identity;

public sealed record RegistrationInput(
    string? Email,
    string? Password,
    string? ConfirmPassword,
    string? DisplayName
);
