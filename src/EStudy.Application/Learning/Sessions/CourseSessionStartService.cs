using System.Security.Cryptography;
using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Learning;
using static EStudy.Application.Learning.CourseSessionCommandPolicy;

namespace EStudy.Application.Learning;

public sealed class CourseSessionStartService(
    ISessionRepository repository,
    IEnrollmentRepository enrollments,
    ICourseRepository courses,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    LearnerOnboardingService onboarding,
    CourseVersionAccess access,
    CourseSessionAccess sessionAccess
)
{
    // A committed request key takes precedence over a subsequent mode or revision conflict.
    public async Task<SessionDto> StartAsync(
        Actor actor,
        Guid enrollmentId,
        Guid lessonId,
        string mode,
        string requestKey,
        bool forceNew,
        CancellationToken ct
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (!TryParseMode(mode, out var sessionMode))
            throw new UseCaseException(
                400,
                "learning.invalid_mode",
                "Mode must be Study, Practice or Test."
            );
        var key = RequireRequestKey(requestKey);
        var enrollment =
            enrollmentId == Guid.Empty
                ? null
                : await enrollments.FindByIdAsync(enrollmentId, ct);
        if (enrollment is null || enrollment.UserId != actor.Id)
            throw new UseCaseException(
                404,
                "content.not_found",
                "Enrollment not found."
            );
        await access.RequireAsync(enrollment.CourseVersionId, ct);
        var version = await courses.FindAsync(enrollment.CourseVersionId, ct);
        var lesson = version?.Lessons.SingleOrDefault(l => l.Id == lessonId);
        if (lesson is null)
            throw new UseCaseException(
                404,
                "content.not_found",
                "Lesson not found."
            );
        var payloadHash = ComputeHash(lessonId, sessionMode, forceNew);
        var request = new StartKey(enrollmentId, key, payloadHash);
        if (
            await ReplayAsync(request, ct, allowMissingSession: true) is
            { } replay
        )
            return replay;
        var courseLesson = await repository.IsAcademicTeacherAsync(
            version!.AuthorId,
            ct
        );
        var now = clock.GetUtcNow();
        var open = await repository.FindOpenAsync(enrollmentId, lessonId, ct);
        if (open is not null && !forceNew)
        {
            if (!courseLesson && open.Mode != sessionMode)
                return await ReplayAsync(request, ct)
                    ?? throw ModeConflict(open.Mode);
            return await ResumeAsync(open, request, now, now, ct);
        }
        var policy = await repository.ReadActiveScoringPolicyAsync(ct);
        var threshold = lesson.PassThresholdOverride
            ?? version!.PassThresholdOverride
            ?? policy.PassThreshold;
        var source =
            lesson.PassThresholdOverride.HasValue ? ThresholdSource.Lesson
            : version!.PassThresholdOverride.HasValue ? ThresholdSource.Course
            : ThresholdSource.Global;
        var session = Session.CreateFromLesson(
            Guid.NewGuid(),
            enrollmentId,
            version!,
            lesson,
            sessionMode,
            key,
            payloadHash,
            threshold,
            source,
            Guid.NewGuid(),
            now,
            policy.Id,
            courseLesson
        );
        if (open is not null)
            open.Abandon(now, Guid.NewGuid());
        repository.Add(session);
        repository.AddRequest(request.Record(session.Id, now));
        try
        {
            await unitOfWork.CommitAsync(ct);
            return SessionDto.FromSession(session);
        }
        catch (UseCaseException ex)
            when (ex.Code
                    is "learning.session_exists"
                        or "learning.request_key_conflict"
                        or "learning.session_concurrent_update"
            )
        {
            // SQL can report either unique index first. Re-read once after the failed commit.
            if (await ReplayAsync(request, ct) is { } winnerByKey)
                return winnerByKey;
            if (ex.Code == "learning.request_key_conflict")
                throw KeyConflict();
            if (ex.Code != "learning.session_exists" || forceNew)
                throw;
            var winner = await repository.FindOpenAsync(
                enrollmentId,
                lessonId,
                ct
            );
            if (winner is null)
                throw;
            if (!courseLesson && winner.Mode != sessionMode)
                throw ModeConflict(winner.Mode);
            return await ResumeAsync(
                winner,
                request,
                now,
                clock.GetUtcNow(),
                ct
            );
        }
    }

    private async Task<SessionDto> ResumeAsync(
        Session session,
        StartKey request,
        DateTimeOffset requestedAt,
        DateTimeOffset observedAt,
        CancellationToken ct
    )
    {
        session.AutoPauseIfIdle(observedAt, Guid.NewGuid());
        repository.AddRequest(request.Record(session.Id, requestedAt));
        try
        {
            await unitOfWork.CommitAsync(ct);
        }
        catch (UseCaseException ex)
            when (ex.Code == "learning.request_key_conflict")
        {
            return await ReplayAsync(request, ct) ?? throw KeyConflict();
        }
        return SessionDto.FromSession(session);
    }

    private async Task<SessionDto?> ReplayAsync(
        StartKey request,
        CancellationToken ct,
        bool allowMissingSession = false
    )
    {
        var recorded = await repository.FindRequestAsync(
            request.EnrollmentId,
            request.Key,
            ct
        );
        if (recorded is null)
            return null;
        if (recorded.PayloadHash != request.PayloadHash)
            throw new UseCaseException(
                409,
                "learning.conflicting_request",
                "The same request key was used with a different lesson, mode or restart choice."
            );
        var session = await repository.FindByIdAsync(recorded.SessionId, ct);
        if (session is null)
            return allowMissingSession ? null : throw KeyConflict();
        return await sessionAccess.ObserveAsync(session, ct);
    }

    private sealed record StartKey(
        Guid EnrollmentId,
        string Key,
        string PayloadHash
    )
    {
        public SessionStartRequest Record(
            Guid sessionId,
            DateTimeOffset requestedAt
        ) =>
            SessionStartRequest.Create(
                Guid.NewGuid(),
                EnrollmentId,
                Key,
                sessionId,
                PayloadHash,
                requestedAt
            );
    }

    private static UseCaseException ModeConflict(SessionMode mode) =>
        new(
            409,
            "learning.session_mode_conflict",
            "An open session for this lesson uses a different mode. Resume it or start over.",
            new Dictionary<string, object?>
            {
                ["existingMode"] = mode.ToString(),
            }
        );

    private static UseCaseException KeyConflict() =>
        new(
            409,
            "learning.request_key_conflict",
            "The same request key was used concurrently."
        );

    // Enum.TryParse also accepts numeric values and composite names.
    private static bool TryParseMode(string? mode, out SessionMode parsed)
    {
        var name = mode?.Trim();
        return Enum.TryParse(name, true, out parsed)
            && string.Equals(
                Enum.GetName(parsed),
                name,
                StringComparison.OrdinalIgnoreCase
            );
    }

    private static string ComputeHash(
        Guid lessonId,
        SessionMode mode,
        bool forceNew
    ) =>
        Convert.ToHexStringLower(
            SHA256.HashData(
                Encoding.UTF8.GetBytes($"{lessonId:D}|{mode}|{forceNew}")
            )
        );
}
