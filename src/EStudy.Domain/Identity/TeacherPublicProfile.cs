using EStudy.Domain.Common;

namespace EStudy.Domain.Identity;

public enum TeacherProfileStatus { Draft, Pending, Approved, Rejected, Returned }

public sealed class TeacherPublicProfile
{
    private TeacherPublicProfile() { }
    public TeacherPublicProfile(Guid id, Guid teacherId, Guid revision)
    {
        if (id == Guid.Empty || teacherId == Guid.Empty || revision == Guid.Empty)
            throw new DomainException("teacher_profile.invalid", "Profile identity required.");
        Id = id;
        TeacherId = teacherId;
        Revision = revision;
    }
    public Guid Id { get; private set; }
    public Guid TeacherId { get; private set; }
    public Guid Revision { get; private set; }
    public TeacherProfileStatus Status { get; private set; }
    public string DisplayName { get; private set; } = "";
    public string Introduction { get; private set; } = "";
    public string Specialties { get; private set; } = "";
    public string Experience { get; private set; } = "";
    public string? Qualifications { get; private set; }
    public Guid? AvatarId { get; private set; }
    public string Levels { get; private set; } = "";
    public string? ReviewReason { get; private set; }
    public Guid? ApprovedSnapshotId { get; private set; }
    public long? VisibleEpoch { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }

    public void Edit(Guid expected, Guid next, string? name, string? introduction, string? specialties,
        string? experience, IReadOnlyList<string>? levels, string? qualifications = null)
    {
        Check(expected, next);
        if (Status == TeacherProfileStatus.Pending)
            throw Conflict();
        var n = Text(name, 160);
        var i = Text(introduction, 2000);
        var s = Text(specialties, 500);
        var e = Text(experience, 2000);
        string[] allowed = ["A1", "A2", "B1", "B2", "C1", "C2"];
        if (levels is null || levels.Count is < 1 or > 6 || levels.Distinct(StringComparer.Ordinal).Count() != levels.Count ||
            levels.Any(l => !allowed.Contains(l, StringComparer.Ordinal)))
            throw new DomainException("teacher_profile.invalid", "Select supported CEFR levels.");
        var credentials = qualifications?.Trim();
        if (credentials?.Length > 1000)
            throw new DomainException("teacher_profile.invalid", "Bằng cấp tối đa 1.000 ký tự.");
        DisplayName = n;
        Introduction = i;
        Specialties = s;
        Experience = e;
        if (credentials is not null)
            Qualifications = credentials;
        Levels = "|" + string.Join("|", allowed.Where(l => levels.Contains(l, StringComparer.Ordinal))) + "|";
        ResetDraft(next);
    }

    public void ChangeAvatar(Guid expected, Guid next, Guid? avatarId)
    {
        Check(expected, next);
        if (Status == TeacherProfileStatus.Pending || avatarId == Guid.Empty)
            throw Conflict();
        AvatarId = avatarId;
        ResetDraft(next);
    }

    public void Submit(Guid expected, Guid next, DateTimeOffset at)
    {
        Check(expected, next);
        if (Status != TeacherProfileStatus.Draft || DisplayName.Length == 0)
            throw Conflict();
        Status = TeacherProfileStatus.Pending;
        Revision = next;
        SubmittedAt = at.ToUniversalTime();
    }

    public TeacherProfileSnapshot Decide(Guid expected, Guid next, Guid reviewer, TeacherProfileStatus outcome,
        string? reason, long teacherEpoch, DateTimeOffset at)
    {
        Check(expected, next);
        if (Status != TeacherProfileStatus.Pending || reviewer == TeacherId || reviewer == Guid.Empty ||
            outcome is not (TeacherProfileStatus.Approved or TeacherProfileStatus.Rejected or TeacherProfileStatus.Returned))
            throw Conflict();
        var note = Text(reason, 1000);
        var snapshot = new TeacherProfileSnapshot(next, this, reviewer, outcome, note, at);
        Status = outcome;
        Revision = next;
        ReviewReason = note;
        if (outcome == TeacherProfileStatus.Approved)
        {
            ApprovedSnapshotId = snapshot.Id;
            VisibleEpoch = teacherEpoch;
        }
        return snapshot;
    }

    public void Hide(Guid expected, Guid next)
    {
        Check(expected, next);
        if (VisibleEpoch is null && Status != TeacherProfileStatus.Pending)
            throw Conflict();
        // Hiding is also withdrawal of any pending public submission. A stale
        // reviewer cannot inadvertently republish after the teacher hides.
        if (Status == TeacherProfileStatus.Pending)
        {
            Status = TeacherProfileStatus.Draft;
            SubmittedAt = null;
        }
        VisibleEpoch = null;
        Revision = next;
    }

    private void Check(Guid expected, Guid next)
    {
        if (expected != Revision || next == Guid.Empty || next == Revision)
            throw Conflict();
    }
    private void ResetDraft(Guid next)
    {
        Status = TeacherProfileStatus.Draft;
        Revision = next;
        ReviewReason = null;
        SubmittedAt = null;
    }
    private static DomainException Conflict() => new("teacher_profile.conflict", "Profile changed or operation is unavailable.");
    private static string Text(string? value, int max)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length < 1 || trimmed.Length > max)
            throw new DomainException("teacher_profile.invalid", "Required public field exceeds its allowed length.");
        return trimmed;
    }
}

public sealed class TeacherProfileSnapshot
{
    private TeacherProfileSnapshot() { }
    internal TeacherProfileSnapshot(Guid id, TeacherPublicProfile profile, Guid reviewer, TeacherProfileStatus outcome, string reason, DateTimeOffset at)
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
