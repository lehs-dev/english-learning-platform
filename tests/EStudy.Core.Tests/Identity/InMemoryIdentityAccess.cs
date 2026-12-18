using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Identity.Access;
using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Provisioning;
using EStudy.Application.Identity.Accounts.Registration;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal sealed class InMemoryIdentityAccess
    : IRegistrationCredentials,
        IRegistrationAccounts,
        IIdentityAccountFacts,
        IAccountProvisioningQueries,
        IAccountUnitOfWork,
        IIdentityTokenCodec,
        IPasswordResetCredentials,
        ITeacherRecoveryCredentials,
        IIdentitySessionCredentials,
        IRecoveryAttemptLimiter
{
    internal Dictionary<Guid, IdentityCredentialSnapshot> Credentials
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, AccountEligibilityState> Accounts
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, string?> DisplayNames { get; private set; } = [];
    internal Dictionary<Guid, string> UserNames { get; private set; } = [];
    internal Dictionary<Guid, string> Passwords { get; private set; } = [];
    internal Dictionary<Guid, int> Failures { get; private set; } = [];
    internal Dictionary<Guid, long> Epochs { get; private set; } = [];
    internal Dictionary<Guid, HashSet<string>> Grants { get; } = [];
    internal HashSet<Guid> TeacherLinks { get; } = [];
    internal HashSet<Guid> LockedOut { get; } = [];
    internal List<AccountAuditEntry> Audits { get; private set; } = [];
    internal List<string> Events { get; } = [];
    internal MfaSessionIdentity? Session { get; set; }
    internal AccountRoleSnapshot? LearnerRole { get; set; } =
        new(Guid.NewGuid(), false, 0, new HashSet<string>(), false);
    internal AccountIdentityCreationResult CreationResult { get; set; } =
        AccountIdentityCreationResult.Created;
    internal bool DuplicateOnCreate { get; set; }
    internal bool DuplicateOnSave { get; set; }
    internal bool RoleAssignmentSucceeds { get; set; } = true;
    internal bool ConfirmationSucceeds { get; set; } = true;
    internal bool ResetSucceeds { get; set; } = true;
    internal bool ChangeEmailSucceeds { get; set; } = true;
    internal bool FailureWriteSucceeds { get; set; } = true;
    internal bool LimiterAllows { get; set; } = true;
    internal bool FailSave { get; set; }
    internal bool FailConfirmationToken { get; set; }
    internal int Saves { get; private set; }
    internal int Commits { get; private set; }
    internal int ResetsAfterFailure { get; private set; }
    internal int SignIns { get; private set; }
    internal bool? LastRememberMe { get; private set; }
    internal TestApplicationTransaction? LastTransaction { get; private set; }

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("begin");
        var credentials = new Dictionary<Guid, IdentityCredentialSnapshot>(
            Credentials
        );
        var accounts = new Dictionary<Guid, AccountEligibilityState>(Accounts);
        var names = new Dictionary<Guid, string?>(DisplayNames);
        var userNames = new Dictionary<Guid, string>(UserNames);
        var passwords = new Dictionary<Guid, string>(Passwords);
        var failures = new Dictionary<Guid, int>(Failures);
        var epochs = new Dictionary<Guid, long>(Epochs);
        var audits = Audits.ToList();
        LastTransaction = new(
            () =>
            {
                Commits++;
                Events.Add("commit");
            },
            () =>
            {
                Credentials = credentials;
                Accounts = accounts;
                DisplayNames = names;
                UserNames = userNames;
                Passwords = passwords;
                Failures = failures;
                Epochs = epochs;
                Audits = audits;
                Events.Add("rollback");
            }
        );
        return Task.FromResult<IApplicationTransaction>(LastTransaction);
    }

    public Task AdvanceAuthorizationAsync(Guid accountId, CancellationToken ct)
    {
        Epochs[accountId] = Epochs.GetValueOrDefault(accountId) + 1;
        Events.Add("epoch");
        return Task.CompletedTask;
    }

    public void AddAudit(AccountAuditEntry entry)
    {
        Audits.Add(entry);
        Events.Add("audit");
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        Saves++;
        Events.Add("save");
        if (DuplicateOnSave)
            throw new DuplicateAccountIdentityException(
                new InvalidOperationException("Duplicate identity index.")
            );
        if (FailSave)
            throw new InvalidOperationException("Rejected persistence.");
        return Task.CompletedTask;
    }

    public void ResetAfterFailedWrite()
    {
        ResetsAfterFailure++;
        Events.Add("reset-tracking");
    }

    public Task<AccountIdentityCreationResult> CreateAsync(
        Guid userId,
        string email,
        string password,
        CancellationToken ct
    )
    {
        Events.Add("create");
        if (DuplicateOnCreate)
            throw new DuplicateAccountIdentityException(
                new InvalidOperationException("Duplicate identity index.")
            );
        if (CreationResult == AccountIdentityCreationResult.Created)
        {
            Credentials.Add(
                userId,
                new(userId, email, false, true, "new-user-stamp")
            );
            UserNames.Add(userId, email);
            Passwords.Add(userId, password);
        }
        return Task.FromResult(CreationResult);
    }

    public Task<bool> AssignLearnerRoleAsync(Guid userId, CancellationToken ct)
    {
        Events.Add("assign-role");
        return Task.FromResult(RoleAssignmentSucceeds);
    }

    public void AddLearner(
        Guid userId,
        string? displayName,
        DateTimeOffset now,
        string? handle = null
    )
    {
        Accounts.Add(userId, new("Learner", "Active", now, false));
        DisplayNames.Add(userId, displayName);
        Events.Add("add-state");
    }

    public Task<AccountRoleSnapshot?> FindRoleAsync(
        string roleName,
        CancellationToken ct
    )
    {
        Events.Add("read-role");
        return Task.FromResult(LearnerRole);
    }

    public Task<TeacherLearnerLinkSnapshot> ReadTeacherLearnerLinkAsync(
        Guid learnerId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<IdentityCredentialSnapshot?> LoadByEmailAsync(
        string email,
        CancellationToken ct
    )
    {
        Events.Add("load-email");
        return Task.FromResult(
            Credentials.Values.SingleOrDefault(user => user.Email == email)
        );
    }

    public Task<IdentityCredentialSnapshot?> LoadByIdAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("load-id");
        return Task.FromResult(Credentials.GetValueOrDefault(userId));
    }

    public Task<IdentityCredentialSnapshot?> ReadAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("read-credentials");
        return Task.FromResult(Credentials.GetValueOrDefault(userId));
    }

    public Task<AccountEligibilityState?> ReadStateAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("read-state");
        return Task.FromResult(Accounts.GetValueOrDefault(userId));
    }

    public Task<AccountEligibilityState?> LoadStateAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("load-state");
        return Task.FromResult(Accounts.GetValueOrDefault(userId));
    }

    public Task<bool> HasTeacherLinkAsync(Guid userId, CancellationToken ct)
    {
        Events.Add("teacher-link");
        return Task.FromResult(TeacherLinks.Contains(userId));
    }

    public Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("read-grants");
        return Task.FromResult<IReadOnlySet<string>>(
            Grants.GetValueOrDefault(userId) ?? []
        );
    }

    public Task<string> GenerateConfirmationTokenAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("confirmation-token");
        if (FailConfirmationToken)
            throw new InvalidOperationException("Token provider failed.");
        return Task.FromResult("raw-confirmation");
    }

    public Task<bool> ConfirmEmailAsync(
        Guid userId,
        string token,
        CancellationToken ct
    )
    {
        Events.Add("confirm:" + token);
        if (ConfirmationSucceeds)
            Credentials[userId] = Credentials[userId] with
            {
                EmailConfirmed = true,
            };
        return Task.FromResult(ConfirmationSucceeds);
    }

    public Task<string> GenerateResetTokenAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("reset-token");
        return Task.FromResult("raw-reset");
    }

    public Task<bool> ResetPasswordAsync(
        Guid userId,
        string token,
        string password,
        CancellationToken ct
    )
    {
        Events.Add("reset-password:" + token);
        if (ResetSucceeds)
        {
            Passwords[userId] = password;
            Credentials[userId] = Credentials[userId] with
            {
                HasPassword = true,
                SecurityStamp = "reset-stamp",
            };
        }
        return Task.FromResult(ResetSucceeds);
    }

    public string Encode(string token)
    {
        Events.Add("encode");
        return "encoded:" + token;
    }

    public string? Decode(string token)
    {
        Events.Add("decode");
        return token.StartsWith("encoded:", StringComparison.Ordinal)
            ? token[8..]
            : null;
    }

    public bool TryAcquire(Guid userId)
    {
        Events.Add("limit:" + userId);
        return LimiterAllows;
    }

    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct) =>
        Task.FromResult(Session);

    public Task<IdentityCredentialSnapshot?> LoadCurrentAsync(
        Guid userId,
        CancellationToken ct
    ) => LoadByIdAsync(userId, ct);

    public Task<bool> IsLockedOutAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult(LockedOut.Contains(userId));

    public Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    )
    {
        Events.Add("verify-password");
        return Task.FromResult(Passwords.GetValueOrDefault(userId) == password);
    }

    public Task<bool> RecordFailedPasswordAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("password-failure");
        if (FailureWriteSucceeds)
            Failures[userId] = Failures.GetValueOrDefault(userId) + 1;
        return Task.FromResult(FailureWriteSucceeds);
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct)
    {
        Events.Add("email-exists");
        return Task.FromResult(
            Credentials.Values.Any(user => user.Email == email)
        );
    }

    public Task<string> GenerateEmailChangeTokenAsync(
        Guid userId,
        string email,
        CancellationToken ct
    )
    {
        Events.Add("email-change-token");
        return Task.FromResult("raw-email-change");
    }

    public Task<bool> ChangeEmailAsync(
        Guid userId,
        string email,
        string token,
        CancellationToken ct
    )
    {
        Events.Add("change-email:" + token);
        if (ChangeEmailSucceeds)
            Credentials[userId] = Credentials[userId] with
            {
                Email = email,
                EmailConfirmed = true,
                SecurityStamp = "changed-email-stamp",
            };
        return Task.FromResult(ChangeEmailSucceeds);
    }

    public Task<bool> PasswordSignInAsync(
        Guid userId,
        string password,
        bool rememberMe,
        CancellationToken ct
    )
    {
        SignIns++;
        LastRememberMe = rememberMe;
        return Task.FromResult(
            !LockedOut.Contains(userId)
                && Passwords.GetValueOrDefault(userId) == password
        );
    }

    public Task SignOutAsync(CancellationToken ct)
    {
        Events.Add("sign-out");
        return Task.CompletedTask;
    }
}
