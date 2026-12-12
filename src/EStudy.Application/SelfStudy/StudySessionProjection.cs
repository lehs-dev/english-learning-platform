using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public static class StudySessionProjection
{
    public static StudySessionResponse Project(SelfStudySession session)
    {
        var completed = session.Status == "Completed";
        var showFeedback = completed || session.Intent != "Test";
        var result = showFeedback
            ? session.Grade()
            : new StudyScore(
                session.Answers.Count,
                session.Activity.Items.Length,
                null,
                null,
                null,
                0,
                []
            );
        var answers = showFeedback
            ? session.Answers
            : session.Answers.ToDictionary(
                pair => pair.Key,
                pair => pair.Value with { Correct = null, Earned = null }
            );
        var items = session
            .Activity.Items.Select(item =>
            {
                var reveal =
                    completed
                    || (
                        showFeedback
                        && (
                            session.Answers.ContainsKey(item.Id)
                            || session.Hints.ContainsKey(item.Id)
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
                            session.Activity.Module == "Video"
                            || session.Activity.Mode == "translate"
                                ? null
                                : item.Audio,
                    };
            })
            .ToArray();
        return new(
            session.Id,
            session.Activity.Id,
            session.Activity.CompletionKey,
            session.Activity.Module,
            session.Activity.Mode,
            session.Activity.Title,
            session.Activity.Level,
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
            session.Drafts,
            session.Hints,
            items
        );
    }
}
