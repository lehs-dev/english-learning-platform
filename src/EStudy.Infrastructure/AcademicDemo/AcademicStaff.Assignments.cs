using System.Security.Cryptography;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicStaff
{
    public sealed record BatchAssignmentInput(Guid RequestId, Guid CourseVersionId, Guid[]? LearnerIds, string[]? ActivityIds,
        string? Title, string? Instructions, DateTimeOffset DueAt, decimal? PassPercent);
    public sealed record ChangeAssignmentInput(Guid? Revision, string Action, string? Instructions, DateTimeOffset? DueAt, string? Feedback);

    public async Task CreateAssignmentsAsync(Actor actor, BatchAssignmentInput input, CancellationToken ct)
    {
        RequireAssignmentAuthority(actor);
        var title = AssignmentText(input.Title, 120);
        var instructions = AssignmentText(input.Instructions, 1200);
        if (input.RequestId == Guid.Empty || input.LearnerIds is not { Length: >= 1 and <= 20 } learners ||
            learners.Contains(Guid.Empty) || learners.Distinct().Count() != learners.Length ||
            input.ActivityIds is not { Length: >= 1 and <= 20 } activities || activities.Any(string.IsNullOrWhiteSpace) ||
            activities.Distinct(StringComparer.Ordinal).Count() != activities.Length)
            throw AcademicStudy.Invalid("Chọn từ 1 đến 20 học viên và từ 1 đến 20 nội dung khác nhau.");
        if (input.PassPercent is { } percent && (percent is <= 0 or > 100 || decimal.Round(percent, 2) != percent))
            throw AcademicStudy.Invalid("Ngưỡng đạt phải lớn hơn 0 và tối đa 100%.");

        var fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            input.CourseVersionId, learners = learners.Order().ToArray(), activities = activities.Order(StringComparer.Ordinal).ToArray(),
            title, instructions, due = input.DueAt.ToUniversalTime(), input.PassPercent
        })));
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        await RequireCurrentAssignmentAuthorityAsync(actor.Id, ct);
        var prior = await db.Set<AcademicAssignmentBatch>().AsNoTracking().SingleOrDefaultAsync(row => row.Id == input.RequestId, ct);
        if (prior is not null)
        {
            if (prior.TeacherId != actor.Id || prior.Fingerprint != fingerprint) throw AssignmentConflict();
            return;
        }
        var now = clock.GetUtcNow();
        if (input.DueAt <= now || input.DueAt > now.AddYears(1)) throw AcademicStudy.Invalid("Chọn hạn nộp hợp lệ.");
        var course = await PublishedCourses.Where(version => version.Id == input.CourseVersionId && version.AuthorId == actor.Id)
            .Include(version => version.Lessons).ThenInclude(lesson => lesson.Blocks).ThenInclude(block => block.Exercise)
            .SingleOrDefaultAsync(ct) ?? throw AcademicStudy.Missing();
        var eligible = await db.Enrollments.AsNoTracking().Where(row => row.CourseVersionId == course.Id &&
            row.Status == EnrollmentStatus.Active && learners.Contains(row.UserId) &&
            db.AccountStates.Any(account => account.UserId == row.UserId && account.AccountKind == "Learner" && !account.IsSuspended))
            .Select(row => row.UserId).Distinct().CountAsync(ct);
        if (eligible != learners.Length) throw AcademicStudy.Missing();

        var targets = GuidedTargets(course).ToDictionary(option => option.Id, option => (Guid?)option.LessonId, StringComparer.Ordinal);
        foreach (var option in await AssignmentOptionsAsync(ct)) targets.Add(option.Id, null);
        if (activities.Any(id => !targets.ContainsKey(id))) throw AcademicStudy.Invalid("Có nội dung không thuộc phạm vi giao bài.");
        db.Add(new AcademicAssignmentBatch { Id = input.RequestId, TeacherId = actor.Id, Fingerprint = fingerprint });
        foreach (var learner in learners)
        foreach (var activity in activities)
        {
            db.Add(new AcademicAssignment
            {
                Id = Guid.NewGuid(), BatchId = input.RequestId, Revision = Guid.NewGuid(), AuthorId = actor.Id, LearnerId = learner,
                Title = title, Instructions = instructions, CourseVersionId = course.Id, ActivityId = activity, LessonId = targets[activity],
                AssignedAt = now, DueAt = input.DueAt.ToUniversalTime(), PassPercent = input.PassPercent
            });
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task ChangeAssignmentAsync(Actor actor, Guid id, ChangeAssignmentInput input, CancellationToken ct)
    {
        RequireAssignmentAuthority(actor);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        await RequireCurrentAssignmentAuthorityAsync(actor.Id, ct);
        var row = await db.Set<AcademicAssignment>().SingleOrDefaultAsync(assignment => assignment.Id == id && assignment.AuthorId == actor.Id, ct)
            ?? throw AcademicStudy.Missing();
        if (row.Revision != input.Revision) throw AssignmentConflict();
        var now = clock.GetUtcNow();
        switch (input.Action)
        {
            case "revoke" when row.RevokedAt is null:
                row.RevokedAt = now;
                break;
            case "feedback":
                row.Feedback = AssignmentText(input.Feedback, 1200);
                break;
            case "edit" when row.RevokedAt is null:
                if (!await PublishedCourses.AnyAsync(version => version.Id == row.CourseVersionId, ct)) throw AcademicStudy.Missing();
                if (input.DueAt is not { } due || due <= now || due > now.AddYears(1))
                    throw AcademicStudy.Invalid("Chọn hạn nộp hợp lệ.");
                if ((await AssignmentActivityAsync([row], ct)).Any(activity => activity.CompletedAt.HasValue && MatchesAssignment(activity, row)))
                    throw AssignmentConflict();
                row.Instructions = AssignmentText(input.Instructions, 1200);
                row.DueAt = due.ToUniversalTime();
                break;
            default:
                throw AssignmentConflict();
        }
        row.Revision = Guid.NewGuid();
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task<object> GuidedAssignmentOptionsAsync(Guid teacher, CancellationToken ct)
    {
        var courses = await PublishedCourses.Where(version => version.AuthorId == teacher)
            .Include(version => version.Lessons).ThenInclude(lesson => lesson.Blocks).ThenInclude(block => block.Exercise)
            .OrderBy(version => version.Title).ThenBy(version => version.Id).ToArrayAsync(ct);
        return courses.Select(version => new { versionId = version.Id, version.Title, targets = GuidedTargets(version) });
    }

    private sealed record GuidedTarget(string Id, string Title, Guid LessonId);

    private static IEnumerable<GuidedTarget> GuidedTargets(CourseVersion version)
    {
        foreach (var lesson in version.Lessons.OrderBy(lesson => lesson.Position))
        {
            yield return new($"lesson:{lesson.Id:D}", "Bài học · " + lesson.Title, lesson.Id);
            foreach (var block in lesson.Blocks.Where(block => block.SchemaVersion == QuizExercise.Version && block.Exercise is not null))
            {
                using var json = JsonDocument.Parse(block.Payload);
                yield return new($"quiz:{block.Exercise!.Id:D}", "Quiz · " + json.RootElement.GetProperty("prompt").GetString(), lesson.Id);
            }
        }
    }

    private async Task<AcademicStudy.StudyActivity[]> AssignmentActivityAsync(IReadOnlyCollection<AcademicAssignment> rows, CancellationToken ct)
    {
        if (rows.Count == 0) return [];
        var since = rows.Min(row => row.AssignedAt);
        var learners = rows.Select(row => row.LearnerId).Distinct().ToArray();
        var result = rows.Any(row => row.LessonId is null)
            ? (await AcademicStudy.SelfStudyActivityAsync(db, since, learners, ct)).ToList() : [];
        var courses = rows.Where(row => row.LessonId.HasValue).Select(row => row.CourseVersionId).Distinct().ToArray();
        if (courses.Length == 0) return result.ToArray();
        var query = from session in db.Sessions.AsNoTracking()
                    join enrollment in db.Enrollments.AsNoTracking() on session.EnrollmentId equals enrollment.Id
                    where courses.Contains(session.CourseVersionId) && learners.Contains(enrollment.UserId) && session.StartedAt >= since
                    select new { Session = session, enrollment.UserId };
        if (rows.Any(row => row.ActivityId.StartsWith("lesson:", StringComparison.Ordinal)))
        {
            var lessons = await query.Select(row => new { row.Session.Id, row.UserId, row.Session.LessonTitle, row.Session.LessonId,
                row.Session.CourseVersionId, row.Session.Status, row.Session.StartedAt, row.Session.UpdatedAt, row.Session.CompletedAt,
                Score = row.Session.Completion == null ? null : row.Session.Completion.ScorePercent }).ToArrayAsync(ct);
            result.AddRange(lessons.Select(row => new AcademicStudy.StudyActivity(row.Id, row.UserId, row.LessonTitle, "Course",
                row.Status == SessionStatus.Active || row.Status == SessionStatus.Paused ? "InProgress" : row.Status.ToString(),
                row.UpdatedAt, row.CompletedAt, row.Score, $"lesson:{row.LessonId:D}", StartedAt: row.StartedAt, CourseVersionId: row.CourseVersionId)));
        }
        if (rows.Any(row => row.ActivityId.StartsWith("quiz:", StringComparison.Ordinal)))
        {
            var attempts = await (from row in query
                                  join attempt in db.Set<AnswerSubmission>().AsNoTracking() on row.Session.Id equals attempt.SessionId
                                  where attempt.EvaluatorVersion == QuizExercise.Version &&
                                      (row.Session.Mode != SessionMode.Test || row.Session.Status == SessionStatus.Completed)
                                  select new { row.UserId, row.Session.CourseVersionId, row.Session.StartedAt, row.Session.LessonTitle,
                                      attempt.Id, attempt.ExerciseId, attempt.OccurredAt, attempt.EarnedPoints, attempt.MaxPoints }).ToArrayAsync(ct);
            result.AddRange(attempts.Select(row => new AcademicStudy.StudyActivity(row.Id, row.UserId, row.LessonTitle, "Quiz",
                "Completed", row.OccurredAt, row.OccurredAt, 100m * row.EarnedPoints / row.MaxPoints, $"quiz:{row.ExerciseId:D}",
                StartedAt: row.StartedAt, CourseVersionId: row.CourseVersionId)));
        }
        return result.ToArray();
    }

    private static string AssignmentText(string? value, int limit) => value?.Trim() is { Length: > 0 } text && text.Length <= limit
        ? text : throw AcademicStudy.Invalid("Điền nội dung nhiệm vụ trong độ dài cho phép.");

    private static void RequireAssignmentAuthority(Actor actor)
    {
        if (actor.AccountKind != "Teacher" || !actor.Has(Permissions.Create))
            throw new UseCaseException(403, "academic.assignment_forbidden", "Bạn không có quyền giao nhiệm vụ.");
    }

    private async Task RequireCurrentAssignmentAuthorityAsync(Guid actorId, CancellationToken ct)
    {
        var current = await identity.GetActorAsync(actorId, ct)
            ?? throw new UseCaseException(401, "identity.account_unavailable", "Tài khoản hiện không thể giao bài.");
        RequireAssignmentAuthority(current);
    }

    private static UseCaseException AssignmentConflict() =>
        new(409, "academic.assignment_changed", "Nhiệm vụ hoặc yêu cầu giao bài đã thay đổi. Hãy tải lại.");
}
