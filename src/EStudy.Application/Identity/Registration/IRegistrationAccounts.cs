namespace EStudy.Application.Identity;

public interface IRegistrationAccounts
{
    void AddLearner(
        Guid userId,
        string? displayName,
        DateTimeOffset now,
        string? handle = null
    );
}
