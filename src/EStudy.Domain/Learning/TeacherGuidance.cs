using EStudy.Domain.Common;

namespace EStudy.Domain.Learning;

public sealed class TeacherOffering
{
    private TeacherOffering() { }
    public TeacherOffering(Guid id, Guid teacherId, Guid courseId, Guid revision, int? capacity, bool open, DateTimeOffset now)
    {
        if (new[] { id, teacherId, courseId, revision }.Any(x => x == Guid.Empty))
            throw Invalid();
        Id = id;
        TeacherId = teacherId;
        CourseId = courseId;
        Revision = revision;
        Capacity = ValidateCapacity(capacity);
        IsOpen = open;
        CreatedAt = now.ToUniversalTime();
    }
    public Guid Id { get; private set; }
    public Guid TeacherId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid Revision { get; private set; }
    public int? Capacity { get; private set; }
    public bool IsOpen { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public void Change(Guid expected, Guid next, int? capacity, bool open)
    {
        if (expected != Revision || next == Guid.Empty || next == expected)
            throw new DomainException("guided.stale_offering", "Refresh offering before changing.");
        Capacity = ValidateCapacity(capacity);
        IsOpen = open;
        Revision = next;
    }
    public bool HasSeat(int active) => active >= 0 && (Capacity is null || active < Capacity);
    private static int? ValidateCapacity(int? capacity) => capacity is <= 0 ? throw Invalid() : capacity;
    private static DomainException Invalid() => new("guided.invalid_offering", "Identifiers and positive capacity required.");
}

public sealed class LearningRelationship
{
    private LearningRelationship() { }
    public const string SharingPolicy = "guided/1";

    public LearningRelationship(Guid id, TeacherOffering offering, Enrollment enrollment, Guid expectedOfferingRevision,
        Guid requestId, string alias, string teacherDisplayName, long teacherEpoch, long learnerEpoch, DateTimeOffset now,
        LearningRelationship? previous = null)
    {
        if (id == Guid.Empty || requestId == Guid.Empty || expectedOfferingRevision != offering.Revision ||
            enrollment.UserId == offering.TeacherId || enrollment.Status == EnrollmentStatus.Withdrawn ||
            teacherEpoch < 0 || learnerEpoch < 0 || now < enrollment.EnrolledAt)
            throw new DomainException("guided.invalid_relationship", "Eligible pinned enrollment and consent are required.");
        if (previous is not null && (previous.EndedAt is null || previous.EndedAt > now ||
            previous.Id == id || previous.EnrollmentId != enrollment.Id || previous.CourseVersionId != enrollment.CourseVersionId ||
            previous.LearnerId != enrollment.UserId || previous.TeacherId == offering.TeacherId))
            throw new DomainException("guided.invalid_transfer", "Transfer requires ended consent and the same pinned enrollment with a different Teacher.");
        TransferFromRelationshipId = previous?.Id;
        TransferFromRevision = previous?.Revision;
        Id = id;
        OfferingId = offering.Id;
        TeacherId = offering.TeacherId;
        LearnerId = enrollment.UserId;
        EnrollmentId = enrollment.Id;
        CourseVersionId = enrollment.CourseVersionId;
        OfferingRevisionAtJoin = expectedOfferingRevision;
        JoinRequestId = requestId;
        Alias = ValidateAlias(alias);
        TeacherDisplayName = teacherDisplayName;
        SharingPolicyVersion = SharingPolicy;
        ConsentedAt = ActivatedAt = now.ToUniversalTime();
        TeacherEpochAtActivation = teacherEpoch;
        LearnerEpochAtActivation = learnerEpoch;
        Revision = id;
    }
    public Guid Id { get; private set; }
    public Guid OfferingId { get; private set; }
    public Guid TeacherId { get; private set; }
    public Guid LearnerId { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public Guid OfferingRevisionAtJoin { get; private set; }
    public Guid JoinRequestId { get; private set; }
    public Guid? TransferFromRelationshipId { get; private set; }
    public Guid? TransferFromRevision { get; private set; }
    public string Alias { get; private set; } = null!;
    public string TeacherDisplayName { get; private set; } = null!;
    public string SharingPolicyVersion { get; private set; } = null!;
    public DateTimeOffset ConsentedAt { get; private set; }
    public DateTimeOffset ActivatedAt { get; private set; }
    public long TeacherEpochAtActivation { get; private set; }
    public long LearnerEpochAtActivation { get; private set; }
    public Guid Revision { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public Guid? EndedBy { get; private set; }
    public string? EndReason { get; private set; }
    public string? EndKind { get; private set; }

    public void End(Guid expected, Guid next, Guid actor, string? reason, DateTimeOffset now)
    {
        if (actor != LearnerId && actor != TeacherId)
            throw Conflict();
        var note = reason?.Trim();
        if (actor == TeacherId && string.IsNullOrEmpty(note) || note?.Length > 1000)
            throw new DomainException("guided.invalid_reason", "Teacher end requires a reason of at most 1000 characters.");
        EndCore(expected, next, actor, note, actor == LearnerId ? "LearnerEnded" : "TeacherEnded", now);
    }

    // The moderator and private reason are persisted in the assigned report
    // transaction/audit. Do not disclose private intake text to either party.
    public void EndForDispute(Guid expected, Guid next, DateTimeOffset now) =>
        EndCore(expected, next, null, "moderation_dispute", "Revoked", now);

    public void Revoke(Guid next, DateTimeOffset now) =>
        EndCore(Revision, next, null, "authorization_changed", "Revoked", now);

    private void EndCore(Guid expected, Guid next, Guid? actor, string? reason, string kind, DateTimeOffset now)
    {
        if (EndedAt.HasValue || expected != Revision || next == Guid.Empty || next == Revision || now < ActivatedAt)
            throw Conflict();
        Revision = next;
        EndedAt = now.ToUniversalTime();
        EndedBy = actor;
        EndReason = reason;
        EndKind = kind;
    }
    public static string ValidateAlias(string? alias)
    {
        var text = alias?.Trim() ?? "";
        if (text.Length is < 1 or > 80)
            throw new DomainException("guided.invalid_alias", "Provide a sharing alias of 1–80 characters.");
        return text;
    }
    private static DomainException Conflict() => new("guided.relationship_conflict", "Relationship changed or already ended.");
}
