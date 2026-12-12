namespace EStudy.Domain.Governance;

// F02: Investigate is an audited action under Assigned, not a persisted stage.
public enum ModerationStage
{
    Open,
    Assigned,
    Resolved,
    Dismissed,
}
