using EStudy.Domain.Common;

namespace EStudy.Domain.Identity.Profiles;

public sealed class AccountProfile
{
    private AccountProfile() { }

    public Guid UserId { get; private set; }
    public string AccountKind { get; private set; } = null!;
    public string Handle { get; private set; } = null!;
    public string PublicCode { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string? AvatarUrl { get; private set; }
    public string State { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static AccountProfile Register(
        Guid id,
        string handle,
        string displayName,
        DateTime utc
    ) => Create(id, handle, displayName, "Learner", utc);

    public static AccountProfile ProvisionAdmin(
        Guid id,
        string handle,
        string displayName,
        DateTime utc
    ) => Create(id, handle, displayName, "Admin", utc);

    private static AccountProfile Create(
        Guid id,
        string handle,
        string displayName,
        string kind,
        DateTime utc
    )
    {
        if (
            id == Guid.Empty
            || string.IsNullOrWhiteSpace(handle)
            || handle.Trim().Length is < 3 or > 40
            || utc.Kind != DateTimeKind.Utc
        )
            throw new DomainException(
                "profile.invalid",
                "A user, handle of 3–40 characters and UTC registration time are required."
            );
        var profile = new AccountProfile
        {
            UserId = id,
            Handle = handle.Trim(),
            PublicCode = PublicCodeFor(id),
            State = "Active",
            AccountKind = kind,
            CreatedAt = utc,
        };
        profile.Edit(displayName, null);
        return profile;
    }

    private static string PublicCodeFor(Guid userId) =>
        (
            (ulong)BitConverter.ToInt64(userId.ToByteArray(), 0) & long.MaxValue
        ).ToString("D8");

    public void Edit(string displayName, string? avatarUrl)
    {
        if (
            State != "Active"
            || string.IsNullOrWhiteSpace(displayName)
            || displayName.Trim().Length > 100
            || (
                avatarUrl != null
                && (
                    avatarUrl.Length > 600
                    || !Uri.TryCreate(avatarUrl, UriKind.Absolute, out var uri)
                    || uri.Scheme != "https"
                )
            )
        )
            throw new DomainException(
                "profile.invalid_details",
                "Check display name and HTTPS avatar link."
            );
        DisplayName = displayName.Trim();
        AvatarUrl = avatarUrl;
    }

    public void ChangeState(Guid administrator, string next, string reason)
    {
        if (
            administrator == UserId
            || administrator == Guid.Empty
            || string.IsNullOrWhiteSpace(reason)
            || reason.Length > 600
            || (State, next)
                is not (

                    ("Active", "Suspended" or "Closed")
                    or
                    ("Suspended", "Active" or "Closed")
                )
        )
            throw new DomainException(
                "profile.invalid_transition",
                "A different administrator and a reason are required for this account transition."
            );
        State = next;
    }
}
