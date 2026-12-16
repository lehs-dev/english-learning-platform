using EStudy.Domain.Content;

namespace EStudy.Domain.Learning;

// The response and its grade travel together. A different snapshot must grade it again.
public sealed class SessionAnswer
{
    private readonly SessionActivity? gradedActivity;
    private readonly ExerciseEvaluation? evaluation;
    internal Guid ExerciseId { get; }
    internal Guid ExpectedRevision { get; }
    internal string ResponseJson { get; }

    internal SessionAnswer(
        Guid exerciseId,
        Guid expectedRevision,
        string responseJson
    )
    {
        ExerciseId = exerciseId;
        ExpectedRevision = expectedRevision;
        ResponseJson = responseJson;
    }

    internal SessionAnswer(
        SessionActivity activity,
        Guid expectedRevision,
        string responseJson
    )
        : this(activity.ExerciseId!.Value, expectedRevision, responseJson)
    {
        gradedActivity = activity;
        evaluation = activity.Evaluate(responseJson);
    }

    internal ExerciseEvaluation Evaluate(SessionActivity activity) =>
        ReferenceEquals(gradedActivity, activity)
            ? evaluation!
            : activity.Evaluate(ResponseJson);
}
