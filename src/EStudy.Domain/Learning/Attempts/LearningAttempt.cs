using EStudy.Domain.Catalog;
using EStudy.Domain.Common;

namespace EStudy.Domain.Learning.Attempts;

public sealed class LearningAttempt
{
    private LearningAttempt() { }

    public long Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public long LessonId { get; private set; }
    public string Module { get; private set; } = null!;
    public long? ClassId { get; private set; }
    public long VersionId { get; private set; }
    public Guid RequestId { get; private set; }
    public string Mode { get; private set; } = null!;
    public string Intent { get; private set; } = null!;
    public long? StudyTaskId { get; private set; }
    public bool IsSelfStudy => Module != "Class" && ClassId is null;
    public long? RetryOfId { get; private set; }
    public string? EndReason { get; private set; }
    public byte? Difficulty { get; private set; }
    public string State { get; private set; } = null!;
    public DateTime StartedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public int ActiveSeconds { get; private set; }
    public int CursorNo { get; private set; }
    public decimal? ScorePct { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static LearningAttempt Start(
        Guid learnerId,
        AttemptMaterial material,
        Guid requestId,
        string mode,
        string intent,
        byte? difficulty,
        DateTime utc,
        long? studyTaskId = null
    )
    {
        if (
            utc.Kind != DateTimeKind.Utc
            || learnerId == Guid.Empty
            || requestId == Guid.Empty
            || material.LessonId <= 0
            || material.VersionId <= 0
            || (material.Module == "Class") != material.ClassId.HasValue
            || material.VersionState != "Live"
            || material.Blocks.Count == 0
            || (
                material.CompletionRule == "AllRequired"
                && !material.Blocks.Any(block => block.Required)
            )
            || !LessonVersion.Supports(material.Module, material.CompletionRule)
            || material.Blocks.Any(block =>
                block.VersionId != material.VersionId
            )
        )
            throw new DomainException(
                "learning.invalid_start",
                "Start on a published lesson version."
            );
        mode = StudyModePolicy.Resolve(material, mode, intent);
        if (difficulty is < 1 or > 3)
            throw new DomainException(
                "learning.invalid_mode",
                "Unsupported difficulty."
            );
        if (
            studyTaskId.HasValue
            && (
                studyTaskId <= 0
                || !StudyModePolicy.CountsForStudy(material, mode)
            )
        )
            throw new DomainException(
                "learning.invalid_task",
                "Select a self-study task for the full lesson."
            );
        if (
            material.RetryOfId.HasValue
            && (intent != "Practice" || learnerId != material.RetryOwner)
        )
            throw new DomainException(
                "learning.invalid_retry",
                "Practice only your own missed questions."
            );
        return new()
        {
            LearnerId = learnerId,
            RequestId = requestId,
            Module = material.Module,
            ClassId = material.ClassId,
            LessonId = material.LessonId,
            VersionId = material.VersionId,
            Mode = mode,
            Intent = intent,
            Difficulty = difficulty,
            RetryOfId = material.RetryOfId,
            StudyTaskId = studyTaskId,
            State = "Active",
            CursorNo = material.Blocks.Min(block => block.SortNo),
            StartedAt = utc,
            UpdatedAt = utc,
        };
    }

    public void Pause(DateTime utc)
    {
        RequireActive();
        Observe(utc);
        State = "Paused";
    }

    public void Resume(DateTime utc)
    {
        RequireOpen();
        if (State == "Paused")
        {
            Observe(utc);
            State = "Active";
        }
    }

    public void Abandon(string? reason, DateTime utc)
    {
        RequireOpen();
        if (reason?.Length > 160)
            throw new DomainException(
                "learning.invalid_reason",
                "Reason exceeds 160 characters."
            );
        Observe(utc);
        State = "Abandoned";
        EndReason = reason;
        EndedAt = utc;
    }

    public void Navigate(AttemptMaterial material, long blockId, DateTime utc)
    {
        RequireActive();
        RequirePinned(material);
        if (IsSelfStudy)
            throw new DomainException(
                "learning.invalid_navigation",
                "Free navigation is for class lessons."
            );
        var block = material.Block(blockId);
        Observe(utc);
        CursorNo = block.SortNo;
    }

    public BlockResult Record(
        AttemptMaterial material,
        BlockResult? previous,
        long blockId,
        string kind,
        short? choiceNo,
        string? text,
        int? positionMs,
        DateTime utc
    )
    {
        RequireActive();
        RequirePinned(material);
        var block = material.Block(blockId);
        if (
            previous is not null
            && (
                previous.AttemptId != Id
                || previous.BlockId != blockId
                || previous.VersionId != VersionId
            )
        )
            throw new DomainException(
                "learning.invalid_result",
                "Result does not belong to this block."
            );
        var result = previous ?? new BlockResult(Id, block);
        result.Record(
            block,
            kind,
            material.CompletionRule is "Manual" or "SelfPaced",
            Intent,
            Mode,
            choiceNo,
            text,
            positionMs,
            SecondsAt(utc),
            utc
        );
        CursorNo = block.SortNo;
        Observe(utc);
        return result;
    }

    public AttemptEvaluation Evaluate(
        AttemptMaterial material,
        IReadOnlyCollection<BlockResult> results
    )
    {
        RequirePinned(material);
        if (
            results.Any(result =>
                result.AttemptId != Id || result.VersionId != VersionId
            )
        )
            throw new DomainException(
                "learning.invalid_result",
                "Only results from this attempt may contribute."
            );
        return CompletionPolicy.Evaluate(material, results, Mode);
    }

    public void Complete(
        AttemptMaterial material,
        IReadOnlyCollection<BlockResult> results,
        DateTime utc
    )
    {
        RequireActive();
        var evaluation = Evaluate(material, results);
        if (!evaluation.CanComplete)
            throw new DomainException(
                "learning.required_activity_incomplete",
                "Required activity is incomplete."
            );
        Observe(utc);
        ScorePct = evaluation.ScorePct;
        State = "Completed";
        EndedAt = utc;
    }

    private void RequirePinned(AttemptMaterial material)
    {
        if (
            material.Module != Module
            || material.ClassId != ClassId
            || !LessonVersion.Supports(material.Module, material.CompletionRule)
            || material.LessonId != LessonId
            || material.VersionId != VersionId
            || material.RetryOfId != RetryOfId
            || material.VersionState is not ("Live" or "Retired")
            || (RetryOfId.HasValue && material.RetryOwner != LearnerId)
        )
            throw new DomainException(
                "learning.version_unavailable",
                "This lesson version is not available."
            );
    }

    private void RequireOpen()
    {
        if (State is not ("Active" or "Paused"))
            throw new DomainException(
                "learning.session_not_open",
                "This attempt is closed."
            );
    }

    private void RequireActive()
    {
        RequireOpen();
        if (State != "Active")
            throw new DomainException(
                "learning.session_paused",
                "Resume the attempt first."
            );
    }

    private int SecondsAt(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc || utc < UpdatedAt)
            throw new DomainException(
                "learning.invalid_time",
                "Activity must follow the previous UTC timestamp."
            );
        // Differences of whole-second timestamps preserve elapsed time across frequent progress writes.
        return State == "Active"
            ? checked(
                ActiveSeconds
                + (int)(
                    utc.Ticks / TimeSpan.TicksPerSecond
                    - UpdatedAt.Ticks / TimeSpan.TicksPerSecond
                )
            )
            : ActiveSeconds;
    }

    private void Observe(DateTime utc)
    {
        ActiveSeconds = SecondsAt(utc);
        UpdatedAt = utc;
    }
}
