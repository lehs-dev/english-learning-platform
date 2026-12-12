namespace EStudy.Application.Identity;

public sealed record Actor(
    Guid Id,
    IReadOnlySet<string> Permissions,
    string AccountKind = "Learner"
)
{
    public bool Has(string permission) => Permissions.Contains(permission);
}
