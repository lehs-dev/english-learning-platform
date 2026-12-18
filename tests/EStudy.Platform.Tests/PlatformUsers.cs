internal sealed record PlatformUsers(
    Guid Admin,
    Guid Teacher,
    Guid Learner,
    Guid Friend,
    string Password
);
