namespace EStudy.Infrastructure.AcademicDemo;

internal static class StudySessionResults
{
    internal static object Project(StudySessionState s)
    {
        var completed = s.Status == "Completed";
        var showFeedback = completed || s.Intent != "Test";
        return new
        {
            s.Id,
            activityId = s.Activity.Id,
            s.Activity.CompletionKey,
            s.Activity.Module,
            s.Activity.Mode,
            s.Activity.Title,
            s.Activity.Level,
            s.Intent,
            s.Index,
            s.Status,
            s.StartedAt,
            s.CompletedAt,
            s.IsRetry,
            s.PausedAt,
            s.Revision,
            durationSeconds = s.CompletedAt is { } end
                ? s.DurationUntil(end)
                : (long?)null,
            result = showFeedback
                ? s.Grade()
                : new StudyScore(
                    s.Answers.Count,
                    s.Activity.Items.Length,
                    null,
                    null,
                    null,
                    0,
                    []
                ),
            answers = showFeedback
                ? s.Answers
                : s.Answers.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value with { Correct = null, Earned = null }
                ),
            s.Drafts,
            s.Hints,
            items = s.Activity.Items.Select(item =>
            {
                var reveal =
                    completed
                    || (
                        showFeedback
                        && (
                            s.Answers.ContainsKey(item.Id)
                            || s.Hints.ContainsKey(item.Id)
                        )
                    )
                    || (item.Visible && s.Intent != "Test");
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
                            s.Activity.Module == "Video"
                            || s.Activity.Mode == "translate"
                                ? null
                                : item.Audio,
                    };
            }),
        };
    }
}
