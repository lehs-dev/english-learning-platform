using System.Security.Cryptography;
using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Learning;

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
    // UC-06 (FR-05, BR-019–020, BR-025; P-02): start a lesson session
    // pinned to the enrollment + lesson version. A retry with the same
    // request key returns the same session; the same key with a different
    // payload is a 409. The key is recorded for a resume too, so a key
    // spent on a resume cannot later start a different lesson. An open
    // session for the same enrollment + lesson is resumed when the mode
    // matches; a different mode is a 409 unless the learner explicitly
    // starts over.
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
        if (
            string.IsNullOrWhiteSpace(requestKey)
            || requestKey.Trim().Length > 64
        )
            throw new UseCaseException(
                400,
                "learning.invalid_request_key",
                "A request key is required."
            );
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
        var key = requestKey.Trim();
        var payloadHash = ComputeHash(lessonId, sessionMode, forceNew);
        var recorded = await repository.FindRequestAsync(enrollmentId, key, ct);
        if (recorded is not null)
        {
            if (recorded.PayloadHash != payloadHash)
                throw new UseCaseException(
                    409,
                    "learning.conflicting_request",
                    "The same request key was used with a different lesson, mode or restart choice."
                );
            var answered = await repository.FindByIdAsync(
                recorded.SessionId,
                ct
            );
            if (answered is not null)
                return await sessionAccess.ObserveAsync(answered, ct);
        }
        var courseLesson = await repository.IsAcademicTeacherAsync(
            version!.AuthorId,
            ct
        );
        var now = clock.GetUtcNow();
        var open = await repository.FindOpenAsync(enrollmentId, lessonId, ct);
        if (open is not null && !forceNew)
        {
            if (!courseLesson && open.Mode != sessionMode)
            {
                // UC-06 race fix: spent key wins over mode conflict.
                if (
                    await repository.FindRequestAsync(enrollmentId, key, ct)
                    is not null
                )
                    return await ResolveKeyConflict(
                        enrollmentId,
                        key,
                        payloadHash,
                        ct
                    );
                throw new UseCaseException(
                    409,
                    "learning.session_mode_conflict",
                    "An open session for this lesson uses a different mode. Resume it or start over.",
                    new Dictionary<string, object?>
                    {
                        ["existingMode"] = open.Mode.ToString(),
                    }
                );
            }
            open.AutoPauseIfIdle(now, Guid.NewGuid());
            repository.AddRequest(
                SessionStartRequest.Create(
                    Guid.NewGuid(),
                    enrollmentId,
                    key,
                    open.Id,
                    payloadHash,
                    now
                )
            );
            var resolved = await CommitResolvingKeyConflict(
                enrollmentId,
                key,
                payloadHash,
                ct
            );
            return resolved ?? SessionDto.FromSession(open);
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
        repository.AddRequest(
            SessionStartRequest.Create(
                Guid.NewGuid(),
                enrollmentId,
                key,
                session.Id,
                payloadHash,
                now
            )
        );
        try
        {
            await unitOfWork.CommitAsync(ct);
        }
        catch (UseCaseException ex) when (ex.Code == "learning.session_exists")
        {
            // A concurrent start committed first. The winner is returned
            // only when its mode matches this request (P-02); a different
            // mode is a 409, the same as the sequential flow. The loser's
            // key is recorded against the winner before returning 200, so
            // retrying that key later returns the same session instead of
            // creating a new one after a restart.
            // SQL may report the open-session index before the request-key
            // index. Resolve an already committed key first, regardless of mode.
            if (
                await repository.FindRequestAsync(enrollmentId, key, ct)
                is not null
            )
                return await ResolveKeyConflict(
                    enrollmentId,
                    key,
                    payloadHash,
                    ct
                );
            // A distinct explicit restart must not silently become a resume.
            if (forceNew)
                throw;
            var winner = await repository.FindOpenAsync(
                enrollmentId,
                lessonId,
                ct
            );
            if (winner is null)
                throw;
            if (!courseLesson && winner.Mode != sessionMode)
                throw new UseCaseException(
                    409,
                    "learning.session_mode_conflict",
                    "An open session for this lesson uses a different mode. Resume it or start over.",
                    new Dictionary<string, object?>
                    {
                        ["existingMode"] = winner.Mode.ToString(),
                    }
                );
            winner.AutoPauseIfIdle(clock.GetUtcNow(), Guid.NewGuid());
            repository.AddRequest(
                SessionStartRequest.Create(
                    Guid.NewGuid(),
                    enrollmentId,
                    key,
                    winner.Id,
                    payloadHash,
                    now
                )
            );
            var resolved = await CommitResolvingKeyConflict(
                enrollmentId,
                key,
                payloadHash,
                ct
            );
            return resolved ?? SessionDto.FromSession(winner);
        }
        catch (UseCaseException ex)
            when (ex.Code == "learning.request_key_conflict")
        {
            return await ResolveKeyConflict(enrollmentId, key, payloadHash, ct);
        }
        catch (UseCaseException ex)
            when (ex.Code == "learning.session_concurrent_update")
        {
            // UC-06 same-key restart can lose the old revision race.
            if (
                await repository.FindRequestAsync(enrollmentId, key, ct)
                is not null
            )
                return await ResolveKeyConflict(
                    enrollmentId,
                    key,
                    payloadHash,
                    ct
                );
            throw;
        }
        return SessionDto.FromSession(session);
    }

    // A request-key conflict means a concurrent request with the same key
    // committed first. Re-read its recorded answer: same payload returns
    // that session, a different payload is a 409. Null means the commit
    // succeeded and the caller keeps its own result.
    private async Task<SessionDto?> CommitResolvingKeyConflict(
        Guid enrollmentId,
        string key,
        string payloadHash,
        CancellationToken ct
    )
    {
        try
        {
            await unitOfWork.CommitAsync(ct);
        }
        catch (UseCaseException ex)
            when (ex.Code == "learning.request_key_conflict")
        {
            return await ResolveKeyConflict(enrollmentId, key, payloadHash, ct);
        }
        return null;
    }

    private async Task<SessionDto> ResolveKeyConflict(
        Guid enrollmentId,
        string key,
        string payloadHash,
        CancellationToken ct
    )
    {
        var recorded = await repository.FindRequestAsync(enrollmentId, key, ct);
        if (recorded is not null)
        {
            if (recorded.PayloadHash != payloadHash)
                throw new UseCaseException(
                    409,
                    "learning.conflicting_request",
                    "The same request key was used with a different lesson, mode or restart choice."
                );
            var answered = await repository.FindByIdAsync(
                recorded.SessionId,
                ct
            );
            if (answered is not null)
                return await sessionAccess.ObserveAsync(answered, ct);
        }
        throw new UseCaseException(
            409,
            "learning.request_key_conflict",
            "The same request key was used concurrently."
        );
    }

    // Strict names only: Enum.TryParse would also accept "0" and "1".
    private static bool TryParseMode(string? mode, out SessionMode parsed)
    {
        parsed = SessionMode.Study;
        if (string.IsNullOrWhiteSpace(mode))
            return false;
        var name = mode.Trim();
        if (name.Equals("Study", StringComparison.OrdinalIgnoreCase))
        {
            parsed = SessionMode.Study;
            return true;
        }
        if (name.Equals("Practice", StringComparison.OrdinalIgnoreCase))
        {
            parsed = SessionMode.Practice;
            return true;
        }
        if (name.Equals("Test", StringComparison.OrdinalIgnoreCase))
        {
            parsed = SessionMode.Test;
            return true;
        }
        return false;
    }

    private static string ComputeHash(
        Guid lessonId,
        SessionMode mode,
        bool forceNew
    ) =>
        Convert
            .ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes($"{lessonId:D}|{mode}|{forceNew}")
                )
            )
            .ToLowerInvariant();
}
