using EStudy.Domain.Common;

namespace EStudy.Domain.Learning;

// Typed, exact schema v1. There are no general-purpose settings or mutable approved values.
public sealed class ScoringPolicyVersion
{
    public const string GlobalType = "GlobalScoringThreshold";
    public const decimal DefaultThreshold = 80m;

    private ScoringPolicyVersion() { }

    public Guid Id { get; private set; }
    public string PolicyType { get; private set; } = GlobalType;
    public int VersionNumber { get; private set; }
    public int SchemaVersion { get; private set; } = 1;
    public decimal PassThreshold { get; private set; }
    public ScoringPolicyStatus Status { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public DateTimeOffset? EffectiveAt { get; private set; }
    public DateTimeOffset? RetiredAt { get; private set; }
    public Guid Revision { get; private set; }

    public static bool IsThresholdValid(decimal value) =>
        value is >= 0 and <= 100 && decimal.Round(value, 6) == value;

    public static ScoringPolicyVersion Create(
        Guid actor,
        int number,
        decimal threshold,
        DateTimeOffset now
    )
    {
        if (actor == Guid.Empty || number < 2 || !IsThresholdValid(threshold))
            throw new DomainException(
                "policy.invalid_config",
                "Invalid scoring policy."
            );
        return new()
        {
            Id = Guid.NewGuid(),
            VersionNumber = number,
            PassThreshold = threshold,
            CreatedBy = actor,
            CreatedAt = now,
            Revision = Guid.NewGuid(),
            Status = ScoringPolicyStatus.Draft,
        };
    }

    public void Edit(decimal threshold)
    {
        Require(ScoringPolicyStatus.Draft);
        if (!IsThresholdValid(threshold))
            throw new DomainException(
                "policy.invalid_config",
                "Invalid threshold."
            );
        PassThreshold = threshold;
        Revision = Guid.NewGuid();
    }

    public void Approve(Guid actor, DateTimeOffset now)
    {
        Require(ScoringPolicyStatus.Draft);
        if (actor == Guid.Empty || now < CreatedAt)
            throw new DomainException(
                "policy.invalid_transition",
                "Invalid approval."
            );
        ApprovedBy = actor;
        ApprovedAt = now;
        Status = ScoringPolicyStatus.Approved;
        Revision = Guid.NewGuid();
    }

    public void Activate(DateTimeOffset now)
    {
        Require(ScoringPolicyStatus.Approved);
        if (ApprovedAt is null || now < ApprovedAt)
            throw new DomainException(
                "policy.invalid_transition",
                "Invalid activation."
            );
        EffectiveAt = now;
        Status = ScoringPolicyStatus.Active;
        Revision = Guid.NewGuid();
    }

    public void Retire(DateTimeOffset now)
    {
        Require(ScoringPolicyStatus.Active);
        if (EffectiveAt is null || now < EffectiveAt)
            throw new DomainException(
                "policy.invalid_transition",
                "Invalid retirement."
            );
        RetiredAt = now;
        Status = ScoringPolicyStatus.Retired;
        Revision = Guid.NewGuid();
    }

    private void Require(ScoringPolicyStatus status)
    {
        if (Status != status)
            throw new DomainException(
                "policy.invalid_transition",
                "Policy state does not allow this operation."
            );
    }
}
