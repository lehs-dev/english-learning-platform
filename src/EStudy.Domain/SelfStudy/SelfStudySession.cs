using EStudy.Domain.Common;
using EStudy.Domain.Retention;
using static EStudy.Domain.SelfStudy.StudyRuleErrors;

namespace EStudy.Domain.SelfStudy;

public sealed record SelfStudySession(
    Guid Id,
    StudyActivityDefinition Activity,
    string Intent,
    DateTimeOffset StartedAt
)
{
    public int Index { get; private set; }

    public string Status { get; private set; } = "InProgress";
    public Dictionary<string, StudyAnswer> Answers { get; init; } = [];
    public Dictionary<string, string> Drafts { get; init; } = [];
    public Dictionary<string, bool> Hints { get; init; } = [];

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset? PausedAt { get; private set; }

    public long PausedMilliseconds { get; private set; }
    public bool IsRetry { get; init; }

    public Guid Revision { get; private set; }

    public Guid? LastRequestKey { get; private set; }

    public string? LastRequestFingerprint { get; private set; }

    public SelfStudySessionSnapshot Capture() =>
        new(Id, Activity, Intent, StartedAt)
        {
            Index = Index,
            Status = Status,
            Answers = new(Answers),
            Drafts = new(Drafts),
            Hints = new(Hints),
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
            Answers = new(snapshot.Answers),
            Drafts = new(snapshot.Drafts),
            Hints = new(snapshot.Hints),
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
        return Activity with
        {
            Id = Activity.Id + ":retry:" + retry.ToString("N"),
            Items = Activity
                .Items.Where(item => missed.Contains(item.Id))
                .ToArray(),
        };
    }

    public StudyScore Grade() => StudyScore.Calculate(Activity.Items, Answers);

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
                    && !Answers.ContainsKey(item.Id)
                    && input.Value is not null
                )
                    Drafts[item.Id] = value;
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
                if (Answers.ContainsKey(item.Id))
                    return default;
                Drafts[item.Id] = value;
                break;
            case "hint"
                when item is { Type: "text" }
                    && !Answers.ContainsKey(item.Id)
                    && Intent != "Test":
                Hints[item.Id] = true;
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
            case "finish" when Answers.Count == Activity.Items.Length:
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
        if (Answers.TryGetValue(item.Id, out var accepted))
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
        Answers[item.Id] = StudyAnswer.Evaluate(
            item,
            value,
            skip,
            Hints.ContainsKey(item.Id),
            now
        );
        Drafts.Remove(item.Id);
        if (advance)
            MoveToUnansweredOrFinish(now);
        return new(true, review);
    }

    private void MoveToUnansweredOrFinish(DateTimeOffset now)
    {
        var next = Array.FindIndex(Activity.Items, Index + 1, item =>
            !Answers.ContainsKey(item.Id)
        );
        if (next == -1)
            next = Array.FindIndex(Activity.Items, item =>
                !Answers.ContainsKey(item.Id)
            );
        if (next != -1)
            Index = next;
        else
            Complete(now);
    }

    public void Complete(DateTimeOffset now)
    {
        CompletedAt = now;
        Status = "Completed";
    }
}
