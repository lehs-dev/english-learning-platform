namespace EStudy.Domain.Identity;

public sealed class TeacherProfileSnapshot
{
    private TeacherProfileSnapshot() { }

    internal TeacherProfileSnapshot(
        Guid id,
        TeacherPublicProfile profile,
        Guid reviewer,
        TeacherProfileStatus outcome,
        string reason,
        DateTimeOffset at
    )
    {
        Id = id;
        ProfileId = profile.Id;
        SubmittedRevision = profile.Revision;
        ReviewerId = reviewer;
        Outcome = outcome;
        DisplayName = profile.DisplayName;
        Introduction = profile.Introduction;
        Specialties = profile.Specialties;
        Qualifications = profile.Qualifications;
        AvatarId = profile.AvatarId;
        Experience = profile.Experience;
        Levels = profile.Levels;
        Reason = reason;
        DecidedAt = at.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid ProfileId { get; private set; }
    public Guid SubmittedRevision { get; private set; }
    public Guid ReviewerId { get; private set; }
    public TeacherProfileStatus Outcome { get; private set; }
    public string DisplayName { get; private set; } = null!;
    public string Introduction { get; private set; } = null!;
    public string Specialties { get; private set; } = null!;
    public string Experience { get; private set; } = null!;
    public string? Qualifications { get; private set; }
    public Guid? AvatarId { get; private set; }
    public string Levels { get; private set; } = null!;
    public string Reason { get; private set; } = null!;
    public DateTimeOffset DecidedAt { get; private set; }
}
