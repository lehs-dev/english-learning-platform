using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public static class StudySessionProjection
{
    public static StudySessionResponse Project(SelfStudySession session)
    {
        var snapshot = session.Capture();
        var completed = session.Status == "Completed";
        var showFeedback = completed || session.Intent != "Test";
        var result = showFeedback
            ? session.Grade()
            : new StudyScore(
                snapshot.Answers.Count,
                snapshot.Activity.Items.Length,
                null,
                null,
                null,
                0,
                []
            );
        var answers = showFeedback
            ? snapshot.Answers
            : snapshot.Answers.ToDictionary(
                pair => pair.Key,
                pair => pair.Value with { Correct = null, Earned = null }
            );
        var items = snapshot
            .Activity.Items.Select(item =>
            {
                var reveal =
                    completed
                    || (
                        showFeedback
                        && (
                            snapshot.Answers.ContainsKey(item.Id)
                            || snapshot.Hints.ContainsKey(item.Id)
                        )
                    )
                    || (item.Visible && session.Intent != "Test");
                return reveal || item.Type is "confirm" or "rating"
                    ? item
                    : item with
                    {
                        Accepted = null,
                        Correct = null,
                        Reference = null,
                        Explanation = null,
                        Translation = null,
                        Audio =
                            snapshot.Activity.Module == "Video"
                            || snapshot.Activity.Mode == "translate"
                                ? null
                                : item.Audio,
                    };
            })
            .ToArray();
        return new(
            session.Id,
            snapshot.Activity.Id,
            snapshot.Activity.CompletionKey,
            snapshot.Activity.Module,
            snapshot.Activity.Mode,
            snapshot.Activity.Title,
            snapshot.Activity.Level,
            session.Intent,
            session.Index,
            session.Status,
            session.StartedAt,
            session.CompletedAt,
            session.IsRetry,
            session.PausedAt,
            session.Revision,
            session.CompletedAt is { } end ? session.DurationUntil(end) : null,
            result,
            answers,
            snapshot.Drafts,
            snapshot.Hints,
            items
        );
    }
}
