using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record SessionDto(
    Guid Id,
    Guid EnrollmentId,
    Guid CourseVersionId,
    Guid LessonId,
    string LessonTitle,
    string LessonInstruction,
    string Mode,
    string Status,
    int Cursor,
    decimal EffectivePassThreshold,
    string ThresholdSource,
    DateTimeOffset StartedAt,
    DateTimeOffset LastActivityAt,
    int? SnapshotVersion,
    int ActivityCount,
    SessionActivityDto? CurrentActivity,
    SessionModeSettingsDto? ModeSettings,
    DateTimeOffset? PausedAt,
    Guid Revision,
    IReadOnlyList<SessionActivityDto>? Activities,
    IReadOnlyList<AnswerResultDto>? LatestAttempts,
    Guid? ScorePolicyId,
    IReadOnlyList<AnswerResultDto>? QuizAttempts,
    bool IsCourseLesson
)
{
    // Shared by start, replay, resume and the owner-scoped read.
    public static SessionDto FromSession(Session session)
    {
        var legacy = session.SnapshotVersion is null;
        var activities = legacy
            ? new[] { SessionActivityDto.Legacy(session.LessonInstruction) }
            : session
                .Activities.Select(activity =>
                    SessionActivityDto.FromActivity(activity, session)
                )
                .ToArray();
        var current = activities.SingleOrDefault(activity =>
            activity.Position == session.Cursor + 1
        );
        var quizAttempts =
            session.Mode == SessionMode.Test
                ? null
                : AnswerResultDto.QuizHistory(session);
        return new SessionDto(
            session.Id,
            session.EnrollmentId,
            session.CourseVersionId,
            session.LessonId,
            session.LessonTitle,
            session.LessonInstruction,
            session.Mode.ToString(),
            session.Status.ToString(),
            session.Cursor,
            session.EffectivePassThreshold,
            session.ThresholdSource.ToString(),
            session.StartedAt,
            session.LastActivityAt,
            session.SnapshotVersion,
            activities.Length,
            current,
            session.IdleTimeoutSeconds is int idle
            && session.AttemptSelection is string selection
                ? new SessionModeSettingsDto(idle, selection)
                : null,
            session.PausedAt,
            session.Revision,
            activities,
            session
                .AnswerSubmissions.GroupBy(a => a.ExerciseId)
                .Select(g =>
                {
                    var attempt = g.MaxBy(a => a.AttemptNumber)!;
                    return AnswerResultDto.FromSession(
                        session,
                        attempt,
                        session.EffectiveEarnedPoints(attempt)
                    );
                })
                .ToArray(),
            session.ScorePolicyId,
            quizAttempts is { Length: > 0 } ? quizAttempts : null,
            session.IsCourseLesson
        );
    }
}
