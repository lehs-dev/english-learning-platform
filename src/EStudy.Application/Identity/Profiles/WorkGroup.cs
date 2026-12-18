namespace EStudy.Application.Identity.Profiles;

public sealed record WorkGroup(
    long Id,
    string Name,
    string[] Permissions,
    byte[] Stamp
);
