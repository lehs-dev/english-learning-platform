using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Content;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public interface IAcademicTeacherDecisions
{
    Task DecideAcademicAsync(Guid applicationId, TeacherDecisionInput input, bool approve, CancellationToken ct);
}

public sealed class AcademicStaff(StudyDbContext db, AcademicCatalog catalog,
    UserManager<IdentityUser<Guid>> users, ICourseRepository courses, TimeProvider clock,
    IAcademicTeacherDecisions teacherDecisions)
{
    public sealed record AssignmentInput(Guid CourseVersionId, Guid LearnerId, string Title,
        string Instructions, string ActivityId, DateTimeOffset DueAt, Guid RequestId);
    public sealed record SuspensionInput(Guid Revision, bool Suspend, string Reason);
    public sealed record RoleInput(bool? CanCreateCourses);
    public sealed record DecisionInput(Guid Revision, bool Approve, string? Reason, Guid? RequestId);
    public sealed record AnnouncementInput(string Announcement);

    private IQueryable<CourseVersion> PublishedCourses => db.CourseVersions.AsNoTracking().Where(course =>
        course.Status == PublicationStatus.Published &&
        db.Set<PublicationWindow>().Any(window => window.CourseVersionId == course.Id && window.EndedAt == null) &&
        !db.Set<CourseVersionAccessBlock>().Any(block => block.CourseVersionId == course.Id));

    public async Task<object> TeacherDirectoryAsync(CancellationToken ct)
    {
        var rows = await (from course in PublishedCourses
                          join account in db.AccountStates.AsNoTracking() on course.AuthorId equals account.UserId
                          where account.AccountKind == "Teacher" && !account.IsSuspended
                          orderby account.DisplayName, course.Title
                          select new { TeacherId = account.UserId, Name = account.DisplayName, course.Id, course.Title,
                              course.Level, course.PriceVnd }).ToListAsync(ct);
        return rows.GroupBy(row => (row.TeacherId, row.Name)).Select(group => new
        {
            id = group.Key.TeacherId, name = group.Key.Name,
            courses = group.Select(course => new { course.Id, course.Title, level = course.Level.ToString(), course.PriceVnd })
        });
    }

    public async Task<object> TeacherDashboardAsync(Actor actor, CancellationToken ct)
    {
        var teacher = actor.Id;
        var versions = db.CourseVersions.AsNoTracking().Where(v => v.AuthorId == teacher);
        var roster = await (from enrollment in db.Enrollments
                            join version in db.CourseVersions on enrollment.CourseVersionId equals version.Id
                            join account in db.AccountStates on enrollment.UserId equals account.UserId
                            where version.AuthorId == teacher && enrollment.Status != EnrollmentStatus.Withdrawn
                            orderby version.Title, account.DisplayName
                            select new
                            {
                                versionId = version.Id, courseTitle = version.Title,
                                learnerId = account.UserId, name = account.DisplayName,
                                status = enrollment.Status.ToString(),
                                completed = db.Sessions.Count(s => s.EnrollmentId == enrollment.Id &&
                                    s.Status == SessionStatus.Completed)
                            }).ToListAsync(ct);
        var assignmentRows = await db.Set<AcademicAssignment>().AsNoTracking().Where(x => x.AuthorId == teacher)
            .OrderByDescending(x => x.DueAt).ToListAsync(ct);
        var now = clock.GetUtcNow();
        var since = now.AddDays(-30);
        var sessions = assignmentRows.Count == 0 ? [] : await AcademicStudy.SelfStudyActivityAsync(db,
            assignmentRows.Min(row => row.AssignedAt), assignmentRows.Select(row => row.LearnerId).Distinct().ToArray(), ct);
        var assignments = assignmentRows.Select(row => ProjectAssignment(row, sessions, now)).ToArray();
        var learners = roster.DistinctBy(row => row.learnerId).ToDictionary(row => row.learnerId, row => row.name);
        var learnerIds = learners.Keys.ToArray();
        var levels = await db.LearningProfiles.AsNoTracking().Where(row => learnerIds.Contains(row.UserId))
            .GroupBy(row => row.Level).Select(group => new { level = group.Key, count = group.Count() }).ToListAsync(ct);
        var courseActivity = await AcademicStudy.CourseActivityAsync(db, since, teacher, ct);
        var recent = courseActivity.Concat(sessions.Where(s => s.UpdatedAt >= since && learners.ContainsKey(s.LearnerId) &&
            assignmentRows.Any(row => MatchesAssignment(s, row)))).ToArray();
        var graded = recent.Where(row => row.Percent.HasValue).ToArray();
        return new
        {
            roster, assignments, assignmentOptions = catalog.AssignmentOptions.Select(item => new { item.Id, item.Title }),
            completedAssignments = assignments.Where(row => row.CompletedOnTime).Select(row => row.Id),
            learnerCount = learners.Count,
            enrollmentStatuses = roster.GroupBy(row => row.status).Select(group => new { status = group.Key, count = group.Count() }),
            levels = levels.Select(level => new { level = level.level.ToString(), level.count }),
            assignmentStatuses = assignments.GroupBy(row => row.Status).Select(group => new { status = group.Key, count = group.Count() }),
            assignmentCompleted = assignments.Count(row => row.Status is "OnTime" or "Late"),
            scoredSessions = graded.Length, averageScore = graded.Length == 0 ? (decimal?)null : graded.Average(row => row.Percent),
            recentActivity = Recent(recent, learners),
            canCreateCourses = actor.Has(Permissions.Create),
            courseCount = await versions.CountAsync(ct),
            publishedCourseCount = await PublishedCourses.CountAsync(v => v.AuthorId == teacher, ct)
        };
    }

    public async Task CreateAssignmentAsync(Guid teacher, AssignmentInput input, CancellationToken ct)
    {
        var title = input.Title?.Trim();
        var instructions = input.Instructions?.Trim();
        if (title?.Length is not (>= 1 and <= 120) || instructions?.Length is not (>= 1 and <= 1200) ||
            !catalog.AssignmentOptions.Any(p => p.Id == input.ActivityId) || input.RequestId == Guid.Empty ||
            input.DueAt <= clock.GetUtcNow() || input.DueAt > clock.GetUtcNow().AddYears(1))
            throw AcademicStudy.Invalid("Điền tên, hướng dẫn, bài học và hạn giao hợp lệ.");
        if (!await (from version in db.CourseVersions
                    join enrollment in db.Enrollments on version.Id equals enrollment.CourseVersionId
                    where version.AuthorId == teacher && version.Id == input.CourseVersionId &&
                        enrollment.UserId == input.LearnerId && enrollment.Status == EnrollmentStatus.Active
                    select enrollment.Id).AnyAsync(ct))
            throw AcademicStudy.Missing();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var key = "EStudy:AcademicAssignment:" + input.RequestId.ToString("D");
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {key}, @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 8000;
            IF @result < 0 THROW 51070, 'Academic assignment lock unavailable.', 1;
            """, ct);
        var existing = await db.Set<AcademicAssignment>().FindAsync([input.RequestId], ct);
        if (existing is not null)
        {
            if (existing.AuthorId == teacher && existing.LearnerId == input.LearnerId &&
                existing.CourseVersionId == input.CourseVersionId && existing.Title == title &&
                existing.Instructions == instructions && existing.ActivityId == input.ActivityId && existing.DueAt == input.DueAt)
                return;
            throw new UseCaseException(409, "academic.assignment_request_conflict", "Yêu cầu giao bài đã được sử dụng.");
        }
        db.Set<AcademicAssignment>().Add(new()
        {
            Id = input.RequestId, AuthorId = teacher, LearnerId = input.LearnerId, CourseVersionId = input.CourseVersionId,
            ActivityId = input.ActivityId, Title = title, Instructions = instructions,
            AssignedAt = clock.GetUtcNow(), DueAt = input.DueAt.ToUniversalTime()
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<object> AssignmentsAsync(Guid learner, CancellationToken ct)
    {
        var rows = await (from row in db.Set<AcademicAssignment>().AsNoTracking()
                      join version in db.CourseVersions.AsNoTracking() on row.CourseVersionId equals version.Id
                      where row.LearnerId == learner && db.Enrollments.Any(e => e.UserId == learner &&
                          e.CourseVersionId == version.Id && e.Status != EnrollmentStatus.Withdrawn)
                      orderby row.DueAt
                      select new { Assignment = row, Course = version.Title })
            .ToListAsync(ct);
        if (rows.Count == 0) return Array.Empty<object>();
        var now = clock.GetUtcNow();
        var sessions = await AcademicStudy.SelfStudyActivityAsync(db, rows.Min(row => row.Assignment.AssignedAt), [learner], ct);
        return rows.Select(item => ProjectAssignment(item.Assignment, sessions, now, item.Course)).ToArray();
    }

    public async Task<object> AdminDashboardAsync(CancellationToken ct)
    {
        var accounts = await (from state in db.AccountStates.AsNoTracking()
                              join user in db.Users.AsNoTracking() on state.UserId equals user.Id
                              orderby state.AccountKind, state.DisplayName
                              select new { id = user.Id, user.Email, name = state.DisplayName, kind = state.AccountKind,
                                  state.IsSuspended, revision = state.Rev,
                                  canCreateCourses = db.UserRoles.Any(link => link.UserId == user.Id &&
                                      db.Roles.Any(role => role.Id == link.RoleId && role.Name == AcademicBootstrap.CreatorRole)) })
            .ToListAsync(ct);
        var applications = await db.Set<TeacherApplication>().AsNoTracking()
            .OrderByDescending(a => a.SubmittedAt).Select(a => new
            {
                a.Id, name = a.Form.FullName, a.Form.Bio, a.Form.TeachingExperience, a.Form.Motivation,
                a.Form.QualificationSummary, status = a.Status.ToString(), revision = a.Rev, a.DecisionReason,
                needsProvisioning = a.Status == TeacherApplicationStatus.Approved &&
                    !db.Set<TeacherDecisionReceipt>().Any(receipt => receipt.ApplicationId == a.Id) &&
                    !db.Set<TeacherAccountLink>().Any(link => link.LearnerId == a.ApplicantLearnerId)
            }).ToListAsync(ct);
        var since = clock.GetUtcNow().AddDays(-30);
        var selfStudy = await AcademicStudy.SelfStudyActivityAsync(db, since, null, ct);
        var courseActivity = await AcademicStudy.CourseActivityAsync(db, since, null, ct);
        var recent = selfStudy.Concat(courseActivity).ToArray();
        var courses = await db.CourseVersions.AsNoTracking().Select(course => new
        {
            course.Id, course.Title, course.Level, course.AuthorId, course.Number, course.Status,
            visible = PublishedCourses.Any(published => published.Id == course.Id)
        }).ToListAsync(ct);
        var names = accounts.ToDictionary(row => row.id, row => row.name);
        var courseRows = courses.Select(course => new
        {
            course.Id, course.Title, level = course.Level.ToString(), author = names.GetValueOrDefault(course.AuthorId), course.Number,
            status = course.Status == PublicationStatus.Published && !course.visible ? "Unlisted" : course.Status.ToString()
        }).OrderBy(course => course.Title).ThenByDescending(course => course.Number).ToArray();
        var enrollmentRows = await (from enrollment in db.Enrollments.AsNoTracking()
                                    join account in db.AccountStates on enrollment.UserId equals account.UserId
                                    join course in db.CourseVersions on enrollment.CourseVersionId equals course.Id
                                    orderby enrollment.EnrolledAt descending, enrollment.Id
                                    select new { enrollment.Id, name = account.DisplayName, course = course.Title,
                                        enrollment.EnrolledAt, status = enrollment.Status.ToString() }).ToListAsync(ct);
        return new
        {
            accounts, applications, courseRows, enrollmentRows,
            courses = courses.Count,
            published = courses.Count(course => course.visible),
            pending = courses.Count(course => course.Status == PublicationStatus.InReview),
            accountKinds = accounts.GroupBy(row => row.kind).Select(group => new { kind = group.Key, count = group.Count() }),
            courseStatuses = courseRows.GroupBy(course => course.status).Select(group => new { status = group.Key, count = group.Count() }),
            applicationStatuses = applications.GroupBy(row => row.status).Select(group => new { status = group.Key, count = group.Count() }),
            enrollments = enrollmentRows.Count,
            studySessions = await db.Set<AcademicSession>().CountAsync(ct),
            courseSessions = await db.Sessions.CountAsync(ct),
            moduleUsage = recent.GroupBy(row => row.Module).Select(group => new { module = group.Key, count = group.Count() }),
            recentActivity = Recent(recent, names),
            results = ProjectActivity(recent.Where(row => row.CompletedAt.HasValue), names, 150),
            announcement = await AnnouncementAsync(ct)
        };
    }

    public async Task SuspendAsync(Actor admin, Guid id, SuspensionInput input, CancellationToken ct)
    {
        var state = await db.AccountStates.FindAsync([id], ct) ?? throw AcademicStudy.Missing();
        if (state.AccountKind == "Admin") throw AcademicStudy.Invalid("Tài khoản quản trị demo được bảo vệ.");
        var user = await users.FindByIdAsync(id.ToString()) ?? throw AcademicStudy.Missing();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        state.ChangeSuspension(admin.Id, input.Revision, input.Suspend, input.Reason, clock.GetUtcNow());
        AcademicBootstrap.Check(await users.UpdateSecurityStampAsync(user));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task SetTeacherRoleAsync(Guid id, RoleInput input, CancellationToken ct)
    {
        if (!input.CanCreateCourses.HasValue) throw AcademicStudy.Invalid("Chọn cấp hoặc thu quyền soạn khóa.");
        var state = await db.AccountStates.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == id, ct);
        if (state?.AccountKind != "Teacher") throw AcademicStudy.Missing();
        var user = await users.FindByIdAsync(id.ToString()) ?? throw AcademicStudy.Missing();
        var exists = await users.IsInRoleAsync(user, AcademicBootstrap.CreatorRole);
        if (exists == input.CanCreateCourses) return;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        AcademicBootstrap.Check(exists ? await users.RemoveFromRoleAsync(user, AcademicBootstrap.CreatorRole)
            : await users.AddToRoleAsync(user, AcademicBootstrap.CreatorRole));
        AcademicBootstrap.Check(await users.UpdateSecurityStampAsync(user));
        await transaction.CommitAsync(ct);
    }

    public async Task DecideAsync(Guid admin, Guid id, DecisionInput input, CancellationToken ct)
    {
        var reason = input.Approve ? null : input.Reason?.Trim();
        var requestId = input.RequestId ?? input.Revision;
        if (input.Revision == Guid.Empty || requestId == Guid.Empty)
            throw AcademicStudy.Invalid("Thiếu phiên bản hồ sơ hoặc mã yêu cầu.");
        if (!input.Approve && reason is not { Length: >= 1 and <= 1000 })
            throw AcademicStudy.Invalid("Lý do từ chối phải có từ 1 đến 1.000 ký tự.");
        await teacherDecisions.DecideAcademicAsync(id, new(admin, input.Revision, requestId, reason), input.Approve, ct);
    }

    public async Task<string> AnnouncementAsync(CancellationToken ct) =>
        await db.Set<AcademicSite>().AsNoTracking().Where(row => row.Id == 1)
            .Select(row => row.Announcement).SingleOrDefaultAsync(ct) ?? "";

    public async Task PublishAnnouncementAsync(AnnouncementInput input, CancellationToken ct)
    {
        var announcement = input.Announcement?.Trim();
        if (announcement is null || announcement.Length > 400) throw AcademicStudy.Invalid("Thông báo tối đa 400 ký tự.");
        var site = await db.Set<AcademicSite>().FindAsync([1], ct) ?? throw AcademicStudy.Missing();
        site.Announcement = announcement;
        await db.SaveChangesAsync(ct);
    }

    public sealed record CourseEdit(Guid Revision, string Action, string? Title, string? Summary,
        string? Objective, Guid? LessonId, Guid? BlockId, string? Prompt, string? Answer,
        string? Level, int? PriceVnd, IReadOnlyList<string>? Topics);

    public async Task EditDraftAsync(Actor teacher, Guid id, CourseEdit input, CancellationToken ct)
    {
        if (!teacher.Has(Permissions.Create)) throw new UseCaseException(403, "access.denied", "Thiếu quyền soạn khóa học.");
        var course = await courses.FindAsync(id, ct);
        if (course is null || course.AuthorId != teacher.Id) throw AcademicStudy.Missing();
        if (course.Revision != input.Revision || course.Status is not (PublicationStatus.Draft or PublicationStatus.ChangesRequested))
            throw new UseCaseException(409, "academic.course_changed", "Chỉ sửa bản nháp hiện tại. Hãy tải lại.");
        var revision = Guid.NewGuid();
        try
        {
            switch (input.Action)
            {
                case "edit-course":
                {
                    ProficiencyLevel? level = null;
                    if (input.Level is not null)
                    {
                        if (!CourseUseCases.TryParseLevel(input.Level, out var parsed))
                            throw AcademicStudy.Invalid("Chọn trình độ A1–C2.");
                        level = parsed;
                    }
                    Topic[]? topics = null;
                    if (input.Topics is not null)
                    {
                        var ids = CourseUseCases.ResolveTopics(input.Topics).Select(topic => topic.Id).ToArray();
                        topics = await db.Topics.Where(topic => ids.Contains(topic.Id)).ToArrayAsync(ct);
                        if (topics.Length != ids.Length) throw AcademicStudy.Invalid("Danh mục chủ đề chưa sẵn sàng.");
                    }
                    course.EditDetails(input.Title ?? "", input.Summary, input.Objective, revision, level, input.PriceVnd, topics);
                    break;
                }
                case "delete-course" when course.Status == PublicationStatus.Draft && course.ReviewRequests.Count == 0:
                    db.RemoveRange(course.Contributors);
                    db.RemoveRange(course.Lessons);
                    db.Remove(course);
                    break;
                case "delete-lesson" when input.LessonId is Guid lesson:
                    db.Remove(course.RemoveLesson(lesson, revision));
                    break;
                case "delete-exercise" when input.LessonId is Guid lesson && input.BlockId is Guid block:
                    db.Remove(course.RemoveExercise(lesson, block, revision));
                    break;
                case "edit-exercise" when input.LessonId is Guid lesson && input.BlockId is Guid block:
                    course.EditTypingExercise(lesson, block, input.Prompt ?? "", input.Answer ?? "", revision);
                    break;
                default:
                    throw AcademicStudy.Invalid("Không thể thực hiện thao tác này trên bản nháp.");
            }
        }
        catch (DomainException error) { throw new UseCaseException(400, error.Code, error.Message); }
        await db.SaveChangesAsync(ct);
    }

    private static bool MatchesAssignment(AcademicStudy.StudyActivity session, AcademicAssignment assignment) =>
        !session.IsRetry && session.LearnerId == assignment.LearnerId &&
        session.ActivityId is { } id && AcademicCatalog.StudyKey(id) == AcademicCatalog.StudyKey(assignment.ActivityId) &&
        (session.CompletedAt ?? session.UpdatedAt) >= assignment.AssignedAt;

    private static object[] Recent(IEnumerable<AcademicStudy.StudyActivity> activity, IReadOnlyDictionary<Guid, string> names) =>
        ProjectActivity(activity, names, 8);

    private static object[] ProjectActivity(IEnumerable<AcademicStudy.StudyActivity> activity,
        IReadOnlyDictionary<Guid, string> names, int limit) =>
        activity.OrderByDescending(row => row.UpdatedAt).ThenBy(row => row.Id).Take(limit).Select(row => (object)new
        {
            row.Id, name = names.GetValueOrDefault(row.LearnerId), row.Title, row.Module, row.Status,
            row.UpdatedAt, row.CompletedAt, row.Percent
        }).ToArray();

    private static AssignmentView ProjectAssignment(AcademicAssignment row, AcademicStudy.StudyActivity[] activity,
        DateTimeOffset now, string? course = null)
    {
        var matches = activity.Where(session => MatchesAssignment(session, row)).ToArray();
        var first = matches.Where(session => session.CompletedAt.HasValue).MinBy(session => session.CompletedAt);
        var status = first is not null ? (first.CompletedAt <= row.DueAt ? "OnTime" : "Late") :
            row.DueAt < now ? "Overdue" : matches.Any(session => session.Status == "InProgress") ? "InProgress" : "Pending";
        return new(row.Id, row.CourseVersionId, row.AuthorId, row.LearnerId, row.Title, row.Instructions,
            row.ActivityId, row.AssignedAt, row.DueAt, course, status, first?.Percent, status == "OnTime");
    }

    private sealed record AssignmentView(Guid Id, Guid CourseVersionId, Guid AuthorId, Guid LearnerId, string Title,
        string Instructions, string ActivityId, DateTimeOffset AssignedAt, DateTimeOffset DueAt, string? Course, string Status,
        decimal? Percent, bool CompletedOnTime);
}
