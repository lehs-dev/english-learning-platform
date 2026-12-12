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
        var current = session.Activities.SingleOrDefault(a =>
            a.Position == session.Cursor + 1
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
            legacy ? 1 : session.Activities.Count,
            legacy
                    ? (
                        session.Cursor == 0
                            ? SessionActivityDto.Legacy(
                                session.LessonInstruction
                            )
                            : null
                    )
                : current is null ? null
                : SessionActivityDto.FromActivity(current, session),
            session.IdleTimeoutSeconds is int idle
            && session.AttemptSelection is string selection
                ? new SessionModeSettingsDto(idle, selection)
                : null,
            session.PausedAt,
            session.Revision,
            legacy
                ? [SessionActivityDto.Legacy(session.LessonInstruction)]
                : session
                    .Activities.Select(a =>
                        SessionActivityDto.FromActivity(a, session)
                    )
                    .ToArray(),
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
