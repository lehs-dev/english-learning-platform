using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record SessionAssistanceDto(
    Guid ExerciseId,
    string Kind,
    Guid Revision,
    DateTimeOffset OccurredAt,
    IReadOnlyList<string> Content
)
{
    internal static SessionAssistanceDto From(
        Session session,
        SessionAssistance assistance
    )
    {
        var activity = session.Activities.Single(a =>
            a.ExerciseId == assistance.ExerciseId
        );
        return new(
            assistance.ExerciseId,
            assistance.Kind.ToString(),
            assistance.ResultRevision,
            assistance.OccurredAt,
            GetContent(activity, assistance.Kind)
        );
    }

    internal static IReadOnlyList<string> GetContent(
        SessionActivity activity,
        AssistanceKind kind
    ) =>
        kind == AssistanceKind.Hint
            ? [activity.Hint!]
            : ExerciseEvaluator.RevealAnswer(
                activity.EvaluatorVersion!,
                activity.Payload,
                activity.AnswerJson!
            );
}
