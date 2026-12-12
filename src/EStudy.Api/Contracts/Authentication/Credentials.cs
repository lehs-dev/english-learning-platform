internal sealed record Credentials(
    string Email,
    string Password,
    bool RememberMe = false
);
