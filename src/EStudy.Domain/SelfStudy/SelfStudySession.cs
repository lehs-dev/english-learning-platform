using EStudy.Domain.Common;
using EStudy.Domain.Retention;
using static EStudy.Domain.SelfStudy.StudyRuleErrors;

namespace EStudy.Domain.SelfStudy;

public sealed class SelfStudySession
{
    private SelfStudySession(
        Guid id,
        StudyActivityDefinition activity,
        string intent,
        DateTimeOffset startedAt
    )
    {
        Id = id;
        Activity = activity.Copy();
        Intent = intent;
        StartedAt = startedAt;
    }

    private StudyActivityDefinition Activity { get; }
    public Guid Id { get; }
    public string Intent { get; }
    public DateTimeOffset StartedAt { get; }
    public string ActivityId => Activity.Id;
    public string CompletionKey => Activity.CompletionKey;
    public string Title => Activity.Title;
    public string Module => Activity.Module;
    public string Mode => Activity.Mode;
    public int ItemCount => Activity.Items.Length;
    public int Index { get; private set; }

    public string Status { get; private set; } = "InProgress";
    private Dictionary<string, StudyAnswer> MutableAnswers { get; init; } = [];
    public IReadOnlyDictionary<string, StudyAnswer> Answers =>
        MutableAnswers.AsReadOnly();
    private Dictionary<string, string> MutableDrafts { get; init; } = [];
    public IReadOnlyDictionary<string, string> Drafts =>
        MutableDrafts.AsReadOnly();
    private Dictionary<string, bool> MutableHints { get; init; } = [];
    public IReadOnlyDictionary<string, bool> Hints => MutableHints.AsReadOnly();

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset? PausedAt { get; private set; }

    public long PausedMilliseconds { get; private set; }
    public bool IsRetry { get; init; }

    public Guid Revision { get; private set; }

    public Guid? LastRequestKey { get; private set; }

    public string? LastRequestFingerprint { get; private set; }

    public SelfStudySessionSnapshot Capture() =>
        new(Id, Activity.Copy(), Intent, StartedAt)
        {
            Index = Index,
            Status = Status,
            Answers = new(MutableAnswers),
            Drafts = new(MutableDrafts),
            Hints = new(MutableHints),
            CompletedAt = CompletedAt,
            PausedAt = PausedAt,
            PausedMilliseconds = PausedMilliseconds,
            IsRetry = IsRetry,
            Revision = Revision,
            LastRequestKey = LastRequestKey,
            LastRequestFingerprint = LastRequestFingerprint,
        };

    public static SelfStudySession Restore(SelfStudySessionSnapshot snapshot) =>
        new(snapshot.Id, snapshot.Activity, snapshot.Intent, snapshot.StartedAt)
        {
            Index = snapshot.Index,
            Status = snapshot.Status,
            MutableAnswers = new(snapshot.Answers),
            MutableDrafts = new(snapshot.Drafts),
            MutableHints = new(snapshot.Hints),
            CompletedAt = snapshot.CompletedAt,
            PausedAt = snapshot.PausedAt,
            PausedMilliseconds = snapshot.PausedMilliseconds,
            IsRetry = snapshot.IsRetry,
            Revision = snapshot.Revision,
            LastRequestKey = snapshot.LastRequestKey,
            LastRequestFingerprint = snapshot.LastRequestFingerprint,
        };

    public static SelfStudySession Start(
        StudyActivityDefinition activity,
        string intent,
        bool isRetry,
        DateTimeOffset now
    )
    {
        if (
            intent == "Test"
            && (
                activity.Mode == "copy"
                || activity.Items.All(item =>
                    item.Type is "confirm" or "rating"
                )
            )
        )
            throw Invalid(
                "Chế độ kiểm tra chỉ dành cho hoạt động có thể chấm điểm."
            );
        return new(Guid.NewGuid(), activity, intent, now)
        {
            IsRetry = isRetry,
            Revision = Guid.NewGuid(),
        };
    }

    public StudyActivityDefinition RetryActivity(Guid retry)
    {
        var missed = Grade().MissedIds;
        if (Status != "Completed" || missed.Length == 0)
            throw Invalid("Phiên chưa có câu sai để ôn.");
        var copy = Activity.Copy();
        return copy with
        {
            Id = Activity.Id + ":retry:" + retry.ToString("N"),
            Items = copy
                .Items.Where(item => missed.Contains(item.Id))
                .ToArray(),
        };
    }

    public StudyScore Grade() =>
        StudyScore.Calculate(Activity.Items, MutableAnswers);

    public long DurationUntil(DateTimeOffset end) =>
        StudyCalendar.DurationSeconds(StartedAt, end, PausedMilliseconds);

    public StudyRewardReason XpReason =>
        this switch
        {
            { IsRetry: true } => StudyRewardReason.Retry,
            { Activity.Mode: "review" } => StudyRewardReason.Srs,
            _ when Activity.CompletionKey.StartsWith(
                    "tu-vung/set-",
                    StringComparison.Ordinal
                ) => StudyRewardReason.PersonalSet,
            _ => StudyRewardReason.Completion,
        };

    public StudySessionChange Apply(
        StudySessionAction input,
        DateTimeOffset now,
        string? fingerprint
    )
    {
        if (
            input.ExpectedRevision.HasValue != input.RequestKey.HasValue
            || input.RequestKey == Guid.Empty
        )
            throw Invalid("Gửi cùng phiên bản và mã yêu cầu của thao tác.");
        if (input.RequestKey.HasValue && input.RequestKey == LastRequestKey)
        {
            if (
                !string.Equals(
                    fingerprint,
                    LastRequestFingerprint,
                    StringComparison.Ordinal
                )
            )
                throw new DomainException(
                    "academic.request_changed",
                    "Mã yêu cầu này đã dùng cho thao tác khác."
                );
            return default;
        }
        if (
            input.ExpectedRevision.HasValue
            && input.ExpectedRevision != Revision
        )
            throw new DomainException(
                "academic.session_changed",
                "Phiên đã thay đổi ở cửa sổ khác. Hãy tải lại."
            );
        if (Status != "InProgress")
            return default;
        var change = ApplyAction(input, now);
        if (change.Changed)
        {
            Revision = Guid.NewGuid();
            LastRequestKey = input.RequestKey;
            LastRequestFingerprint = fingerprint;
        }
        return change;
    }

    private StudySessionChange ApplyAction(
        StudySessionAction input,
        DateTimeOffset now
    )
    {
        var item = Activity.Items.SingleOrDefault(x => x.Id == input.ItemId);
        var value = input.Value ?? "";
        if (value.Length > 2000)
            throw Invalid("Đáp án tối đa 2.000 ký tự.");
        // A blur save may arrive after a pause has already pinned the draft.
        if (PausedAt.HasValue && input.Action is "draft" or "pause")
            return default;
        if (PausedAt.HasValue && input.Action is not ("resume" or "abandon"))
            throw new DomainException(
                "academic.session_paused",
                "Phiên đã tạm dừng. Hãy tiếp tục trước khi thao tác."
            );
        switch (input.Action)
        {
            case "pause":
                if (
                    item is not null
                    && !MutableAnswers.ContainsKey(item.Id)
                    && input.Value is not null
                )
                    MutableDrafts[item.Id] = value;
                PausedAt = now;
                break;
            case "resume":
                if (PausedAt is not { } pausedAt)
                    return default;
                if (now > pausedAt)
                    PausedMilliseconds += (long)
                        (now - pausedAt).TotalMilliseconds;
                PausedAt = null;
                break;
            case "draft" when item is not null:
                if (MutableAnswers.ContainsKey(item.Id))
                    return default;
                MutableDrafts[item.Id] = value;
                break;
            case "hint"
                when item is { Type: "text" }
                    && !MutableAnswers.ContainsKey(item.Id)
                    && Intent != "Test":
                MutableHints[item.Id] = true;
                break;
            case "answer-next" when item is not null && Intent == "Test":
            case "answer" when item is not null:
                return AcceptAnswer(
                    item,
                    value,
                    input.Skip,
                    input.Action == "answer-next",
                    now
                );
            case "move"
                when input.Index is >= 0 && input.Index < Activity.Items.Length:
                Index = input.Index.Value;
                break;
            case "abandon":
                Status = "Abandoned";
                break;
            case "finish" when MutableAnswers.Count == Activity.Items.Length:
                Complete(now);
                break;
            default:
                throw Invalid("Thao tác không hợp lệ cho phiên này.");
        }
        return new(true);
    }

    private StudySessionChange AcceptAnswer(
        StudyQuestion item,
        string value,
        bool skip,
        bool advance,
        DateTimeOffset now
    )
    {
        if (MutableAnswers.TryGetValue(item.Id, out var accepted))
        {
            if (
                advance
                && (
                    accepted.Value != (skip ? "" : value)
                    || accepted.Skipped != skip
                )
            )
                throw new DomainException(
                    "academic.answer_changed",
                    "Câu này đã được ghi nhận. Hãy tải lại phiên học."
                );
            return default;
        }
        if (advance && item.Id != Activity.Items[Index].Id)
            throw new DomainException(
                "academic.cursor_changed",
                "Vị trí phiên học đã thay đổi. Hãy tải lại."
            );
        VocabularyReviewRequest? review = null;
        if (item.Type == "rating")
        {
            if (skip || !Enum.GetNames<RecallRating>().Contains(value))
                throw Invalid("Chọn một mức độ nhớ hợp lệ.");
            review = new(item.Id, Enum.Parse<RecallRating>(value));
        }
        MutableAnswers[item.Id] = StudyAnswer.Evaluate(
            item,
            value,
            skip,
            MutableHints.ContainsKey(item.Id),
            now
        );
        MutableDrafts.Remove(item.Id);
        if (advance)
            MoveToUnansweredOrFinish(now);
        return new(true, review);
    }

    private void MoveToUnansweredOrFinish(DateTimeOffset now)
    {
        var next = Array.FindIndex(Activity.Items, Index + 1, item =>
            !MutableAnswers.ContainsKey(item.Id)
        );
        if (next == -1)
            next = Array.FindIndex(Activity.Items, item =>
                !MutableAnswers.ContainsKey(item.Id)
            );
        if (next != -1)
            Index = next;
        else
            Complete(now);
    }

    private void Complete(DateTimeOffset now)
    {
        CompletedAt = now;
        Status = "Completed";
    }
}
