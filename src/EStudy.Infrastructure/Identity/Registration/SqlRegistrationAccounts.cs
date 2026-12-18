using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;

namespace EStudy.Infrastructure.Identity.Registration;

internal sealed class SqlRegistrationAccounts(StudyDbContext db)
    : IRegistrationAccounts
{
    public void AddLearner(
        Guid userId,
        string? displayName,
        DateTimeOffset now,
        string? handle = null
    ) =>
        db.AccountStates.Add(
            AccountState.NewLearner(userId, displayName, now, handle)
        );
}
