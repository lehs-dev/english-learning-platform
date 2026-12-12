internal sealed record SignInRequest(
    string Email,
    string Password,
    bool RememberMe = false
);
