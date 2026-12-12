namespace EStudy.Infrastructure.Identity;

// Separate from AccountState so existing users without AccountState are not
// silently backfilled as a particular account kind. Missing row = epoch zero,
// no administrative resource scope.
internal sealed class AccountGovernanceState
{
    private AccountGovernanceState() { }

    internal AccountGovernanceState(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }
    public long AuthorizationEpoch { get; private set; }
    public bool AllLearners { get; private set; }
    public bool AllTeachers { get; private set; }

    internal void Advance() =>
        AuthorizationEpoch = checked(AuthorizationEpoch + 1);

    internal void ChangeScopes(bool allLearners, bool allTeachers)
    {
        if (AllLearners == allLearners && AllTeachers == allTeachers)
            return;
        AllLearners = allLearners;
        AllTeachers = allTeachers;
        Advance();
    }
}
