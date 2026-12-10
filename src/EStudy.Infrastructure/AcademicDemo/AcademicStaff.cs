using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Content;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Domain.Media;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public interface IAcademicTeacherDecisions
{
    Task DecideAcademicAsync(Guid applicationId, TeacherDecisionInput input, bool approve, CancellationToken ct);
    Task ReissueAcademicAsync(Guid teacherId, TeacherReissueInput input, CancellationToken ct);
}

public sealed partial class AcademicStaff(StudyDbContext db, AcademicCatalog catalog,
    UserManager<IdentityUser<Guid>> users, ICourseRepository courses, TimeProvider clock,
    IAcademicTeacherDecisions teacherDecisions, IIdentityAccess identity)
{
    public sealed record AssignmentInput(Guid CourseVersionId, Guid LearnerId, string Title,
        string Instructions, string ActivityId, DateTimeOffset DueAt, Guid RequestId);
    public sealed record SuspensionInput(Guid Revision, bool Suspend, string Reason);
    public sealed record RoleInput(Guid Revision, bool? CanCreateCourses);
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
        var teacherIds = rows.Select(row => row.TeacherId).Distinct().ToArray();
        var applications = await (from link in db.Set<TeacherAccountLink>().AsNoTracking()
                                  join application in db.Set<TeacherApplication>().AsNoTracking() on link.LearnerId equals application.ApplicantLearnerId
                                  where teacherIds.Contains(link.TeacherId) && application.Status == TeacherApplicationStatus.Approved
                                  orderby application.DecidedAt descending, application.Id
                                  select new { link.TeacherId, application.Form.Bio, application.Form.TeachingExperience,
                                      application.Form.QualificationSummary }).ToArrayAsync(ct);
        var applicantProfiles = applications.GroupBy(row => row.TeacherId).ToDictionary(group => group.Key, group => group.First());
        var approvedProfiles = await (from profile in TeacherAccessQuery.VisibleProfiles(db, academicProfile: true)
                                      join snapshot in db.Set<TeacherProfileSnapshot>().AsNoTracking() on profile.ApprovedSnapshotId equals (Guid?)snapshot.Id
                                      where teacherIds.Contains(profile.TeacherId) && snapshot.Outcome == TeacherProfileStatus.Approved
                                      select new { profile.TeacherId, snapshot.DisplayName, snapshot.Introduction, snapshot.Specialties,
                                          snapshot.Experience, snapshot.Levels, snapshot.Qualifications, snapshot.ProfileId,
                                          snapshot.AvatarId }).ToDictionaryAsync(row => row.TeacherId, ct);
        var managedProfiles = (await db.Set<TeacherPublicProfile>().AsNoTracking().Where(profile => teacherIds.Contains(profile.TeacherId))
            .Select(profile => profile.TeacherId).ToArrayAsync(ct)).ToHashSet();
        return rows.GroupBy(row => (row.TeacherId, row.Name)).Select(group =>
        {
            var profile = approvedProfiles.GetValueOrDefault(group.Key.TeacherId);
            var application = profile is null && managedProfiles.Contains(group.Key.TeacherId) ? null :
                applicantProfiles.GetValueOrDefault(group.Key.TeacherId);
            return new
            {
                id = group.Key.TeacherId, name = profile?.DisplayName ?? group.Key.Name,
                introduction = profile?.Introduction ?? application?.Bio, experience = profile?.Experience ?? application?.TeachingExperience,
                specialties = profile?.Specialties, qualifications = profile?.Qualifications ?? application?.QualificationSummary,
                avatarUrl = profile?.AvatarId is null ? null : $"/api/v1/catalog/teachers/{profile.ProfileId:D}/avatar",
                levels = profile?.Levels.Split('|', StringSplitOptions.RemoveEmptyEntries) ?? [],
                courses = group.Select(course => new { course.Id, course.Title, level = course.Level.ToString(), course.PriceVnd })
            };
        });
    }

    public async Task<object> TeacherDashboardAsync(Actor actor, CancellationToken ct)
    {
        var teacher = actor.Id;
        var versions = db.CourseVersions.AsNoTracking().Where(v => v.AuthorId == teacher);
        var enrollmentRows = await (from enrollment in db.Enrollments.AsNoTracking()
                            join version in db.CourseVersions on enrollment.CourseVersionId equals version.Id
                            join account in db.AccountStates on enrollment.UserId equals account.UserId
                            where version.AuthorId == teacher && enrollment.Status != EnrollmentStatus.Withdrawn
                            orderby version.Title, account.DisplayName
                            select new
                            {
                                enrollment.Id, versionId = version.Id, courseTitle = version.Title,
                                learnerId = account.UserId, name = account.DisplayName,
                                status = enrollment.Status.ToString(), enrollment.EnrolledAt,
                                totalLessons = version.Lessons.Count, lastActivity = db.Sessions.Where(s => s.EnrollmentId == enrollment.Id)
                                    .Max(s => (DateTimeOffset?)s.UpdatedAt),
                                completed = db.Sessions.Count(s => s.EnrollmentId == enrollment.Id &&
                                    s.Status == SessionStatus.Completed)
                            }).ToListAsync(ct);
        var enrollmentIds = enrollmentRows.Select(row => row.Id).ToArray();
        var firstCompletions = await db.Sessions.AsNoTracking().Where(session => enrollmentIds.Contains(session.EnrollmentId) &&
            session.Status == SessionStatus.Completed && session.Completion != null)
            .GroupBy(session => new { session.EnrollmentId, session.LessonId })
            .Select(group => new { group.Key.EnrollmentId, first = group.Min(session => session.CompletedAt) }).ToArrayAsync(ct);
        var completedByEnrollment = firstCompletions.ToLookup(row => row.EnrollmentId);
        var quizScores = await (from attempt in db.Set<AnswerSubmission>().AsNoTracking()
                                join session in db.Sessions.AsNoTracking() on attempt.SessionId equals session.Id
                                where enrollmentIds.Contains(session.EnrollmentId) && attempt.EvaluatorVersion == QuizExercise.Version &&
                                    (session.Mode != SessionMode.Test || session.Status == SessionStatus.Completed)
                                group attempt by session.EnrollmentId into grouped
                                select new { id = grouped.Key, score = grouped.Max(attempt => 100m * attempt.EarnedPoints / attempt.MaxPoints) })
            .ToDictionaryAsync(row => row.id, row => row.score, ct);
        var roster = enrollmentRows.Select(row =>
        {
            var completions = completedByEnrollment[row.Id];
            var completedLessons = completions.Count();
            return new
            {
                row.Id, row.versionId, row.courseTitle, row.learnerId, row.name, row.status, row.EnrolledAt, row.lastActivity, row.completed,
                row.totalLessons, completedLessons, completedAt = row.totalLessons > 0 && completedLessons >= row.totalLessons
                    ? completions.Max(completion => completion.first) : null,
                bestQuizPercent = quizScores.TryGetValue(row.Id, out var score) ? score : (decimal?)null
            };
        }).ToArray();
        var assignmentRows = await db.Set<AcademicAssignment>().AsNoTracking().Where(x => x.AuthorId == teacher)
            .OrderByDescending(x => x.DueAt).ToListAsync(ct);
        var now = clock.GetUtcNow();
        var since = now.AddDays(-30);
        var sessions = await AssignmentActivityAsync(assignmentRows, ct);
        var assignments = assignmentRows.Select(row => ProjectAssignment(row, sessions, now)).ToArray();
        var learners = roster.DistinctBy(row => row.learnerId).ToDictionary(row => row.learnerId, row => row.name);
        var learnerIds = learners.Keys.ToArray();
        var levels = await db.LearningProfiles.AsNoTracking().Where(row => learnerIds.Contains(row.UserId))
            .GroupBy(row => row.Level).Select(group => new { level = group.Key, count = group.Count() }).ToListAsync(ct);
        var courseActivity = await AcademicStudy.CourseActivityAsync(db, since, teacher, ct);
        var recent = courseActivity.Concat(sessions.Where(s => s.CourseVersionId is null && s.UpdatedAt >= since && learners.ContainsKey(s.LearnerId) &&
            assignmentRows.Any(row => MatchesAssignment(s, row)))).ToArray();
        var graded = recent.Where(row => row.Percent.HasValue).ToArray();
        return new
        {
            roster, assignments, assignmentOptions = catalog.AssignmentOptions.Select(item => new { item.Id, item.Title }),
            guidedAssignmentOptions = await GuidedAssignmentOptionsAsync(teacher, ct),
            completedAssignments = assignments.Where(row => row.CompletedOnTime).Select(row => row.Id),
            learnerCount = learners.Count,
            enrollmentCount = roster.Length,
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
        if (!await (from version in PublishedCourses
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

    public async Task<IReadOnlyList<AssignmentView>> AssignmentsAsync(Guid learner, CancellationToken ct)
    {
        var rows = await (from row in db.Set<AcademicAssignment>().AsNoTracking()
                      join version in db.CourseVersions.AsNoTracking() on row.CourseVersionId equals version.Id
                      where row.LearnerId == learner && db.Enrollments.Any(e => e.UserId == learner &&
                          e.CourseVersionId == version.Id && e.Status != EnrollmentStatus.Withdrawn)
                      orderby row.DueAt
                      select new { Assignment = row, Course = version.Title })
            .ToListAsync(ct);
        if (rows.Count == 0) return [];
        var now = clock.GetUtcNow();
        var sessions = await AssignmentActivityAsync(rows.Select(row => row.Assignment).ToArray(), ct);
        return rows.Select(item => ProjectAssignment(item.Assignment, sessions, now, item.Course)).ToArray();
    }

    public async Task<object> AdminDashboardAsync(Actor actor, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var accounts = await (from state in db.AccountStates.AsNoTracking()
                              join user in db.Users.AsNoTracking() on state.UserId equals user.Id
                              orderby state.AccountKind, state.DisplayName
                              select new { id = user.Id, user.Email, name = state.DisplayName, kind = state.AccountKind,
                                  state.IsSuspended, revision = state.Rev, state.ActivationState,
                                  createdAt = db.Set<TeacherActivationGrant>().Where(grant => grant.TeacherId == state.UserId)
                                      .Min(grant => (DateTimeOffset?)grant.IssuedAt) ?? state.ActivatedAt,
                                  user.AccessFailedCount, isLocked = user.LockoutEnabled && user.LockoutEnd > now,
                                  teacherLinkUnavailable = db.Set<TeacherAccountLink>().Any(link => link.LearnerId == state.UserId) ||
                                      db.Set<TeacherApplication>().Any(application => application.ApplicantLearnerId == state.UserId &&
                                          (application.Status == TeacherApplicationStatus.Pending || application.Status == TeacherApplicationStatus.Approved)),
                                  canCreateCourses = db.UserRoles.Any(link => link.UserId == user.Id &&
                                      db.Roles.Any(role => role.Id == link.RoleId &&
                                          (role.Name == AcademicBootstrap.CreatorRole || role.Name == TeacherPartnershipStore.TeacherRole))) })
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
            course.Id, course.CourseId, course.Title, course.Level, course.AuthorId, course.Number, course.Status, course.PublishedAt, course.ArchivedAt,
            blocked = db.Set<CourseVersionAccessBlock>().Any(block => block.CourseVersionId == course.Id),
            active = db.Set<PublicationWindow>().Any(window => window.CourseVersionId == course.Id && window.EndedAt == null)
        }).ToListAsync(ct);
        var names = accounts.ToDictionary(row => row.id, row => row.name);
        var courseRows = courses.Select(course => new
        {
            course.Id, course.CourseId, course.Title, level = course.Level.ToString(), course.AuthorId,
            author = names.GetValueOrDefault(course.AuthorId), course.Number, course.PublishedAt,
            status = course.blocked ? "Hidden" : course.ArchivedAt.HasValue ? "Archived" : course.Status == PublicationStatus.Published && !course.active
                ? "Superseded" : course.Status.ToString()
        }).OrderBy(course => course.Title).ThenByDescending(course => course.Number).ToArray();
        var enrollmentRows = await (from enrollment in db.Enrollments.AsNoTracking()
                                    join account in db.AccountStates on enrollment.UserId equals account.UserId
                                    join course in db.CourseVersions on enrollment.CourseVersionId equals course.Id
                                    join teacher in db.AccountStates on course.AuthorId equals teacher.UserId
                                    orderby enrollment.EnrolledAt descending, enrollment.Id
                                    select new { enrollment.Id, learnerId = account.UserId, name = account.DisplayName, course = course.Title,
                                        course.CourseId, enrollment.CourseVersionId, course.AuthorId, teacher = teacher.DisplayName,
                                        enrollment.EnrolledAt, status = enrollment.Status.ToString() }).ToListAsync(ct);
        return new
        {
            accounts, applications, courseRows, enrollmentRows, canManageAccounts = actor.Has(Permissions.AssignRoles),
            canManageDemoAdminStatus = actor.Has(Permissions.AssignRoles) && !await ControlledGovernanceBootstrap.IsInitializedAsync(db, ct),
            courses = courses.Count,
            published = courses.Count(course => course.Status == PublicationStatus.Published && course.active && !course.blocked),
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

    public async Task SuspendAsync(Guid admin, Guid id, SuspensionInput input, CancellationToken ct)
    {
        await using var transaction = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var actor = await RequireAccountAdminAsync(admin, ct);
        if (id == admin) throw new UseCaseException(403, "identity.self_management", "Bạn không thể tự đổi trạng thái tài khoản.");
        var state = await db.AccountStates.FindAsync([id], ct) ?? throw AcademicStudy.Missing();
        var user = await users.FindByIdAsync(id.ToString()) ?? throw AcademicStudy.Missing();
        var now = clock.GetUtcNow();
        if (state.AccountKind == "Admin")
        {
            var targetRoles = await users.GetRolesAsync(user);
            if (await ControlledGovernanceBootstrap.IsInitializedAsync(db, ct) || targetRoles.Count != 1 ||
                targetRoles[0] != AcademicBootstrap.AdminRole || !(await CurrentIdentityGrants.ReadGovernanceAsync(db, id, ct)).IsSubsetOf(actor.Permissions))
                throw new UseCaseException(403, "academic.admin_status_forbidden", "Chỉ quản lý tài khoản Admin demo trong cùng phạm vi quyền.");
            if (input.Suspend && !await HasOtherActiveDemoAdminAsync(id, now, ct))
                throw new UseCaseException(409, "academic.last_admin", "Cần giữ ít nhất một quản trị viên demo đang hoạt động.");
        }
        var prior = state.IsSuspended;
        state.ChangeSuspension(admin, input.Revision, input.Suspend, input.Reason, now);
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) throw AccountChanged();
        db.Set<GovernanceAuditLog>().Add(new(admin, "academic.account.suspension", "Account", id, now, state.Rev,
            new { suspendedBefore = prior, suspendedAfter = state.IsSuspended, reason = input.Reason.Trim() }));
        await AuthorizationEpochs.AdvanceAsync(db, [id], ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private Task<bool> HasOtherActiveDemoAdminAsync(Guid id, DateTimeOffset now, CancellationToken ct) =>
        (from state in db.AccountStates.AsNoTracking()
         join user in db.Users.AsNoTracking() on state.UserId equals user.Id
         join membership in db.UserRoles on user.Id equals membership.UserId
         join role in db.Roles on membership.RoleId equals role.Id
         where user.Id != id && state.AccountKind == "Admin" && state.ActivationState == "Active" && !state.IsSuspended &&
             user.EmailConfirmed && (!user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= now) &&
             role.Name == AcademicBootstrap.AdminRole && !db.Set<RoleGovernanceState>().Any(status => status.RoleId == role.Id && status.ArchivedAt != null)
         select user.Id).AnyAsync(ct);

    public async Task SetTeacherRoleAsync(Guid admin, Guid id, RoleInput input, CancellationToken ct)
    {
        if (!input.CanCreateCourses.HasValue || input.Revision == Guid.Empty)
            throw AcademicStudy.Invalid("Chọn cấp hoặc thu quyền trên phiên bản tài khoản hiện tại.");
        await using var transaction = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        await RequireAccountAdminAsync(admin, ct);
        var state = await db.AccountStates.SingleOrDefaultAsync(x => x.UserId == id, ct);
        if (state is not { AccountKind: "Teacher", ActivationState: "Active", IsSuspended: false }) throw AcademicStudy.Missing();
        if (state.Rev != input.Revision) throw AccountChanged();
        var user = await users.FindByIdAsync(id.ToString()) ?? throw AcademicStudy.Missing();
        var role = await db.Set<TeacherDecisionReceipt>().AnyAsync(row => row.TeacherId == id, ct)
            ? TeacherPartnershipStore.TeacherRole : AcademicBootstrap.CreatorRole;
        var exists = await users.IsInRoleAsync(user, role);
        if (exists == input.CanCreateCourses) return;
        var result = exists ? await users.RemoveFromRoleAsync(user, role) : await users.AddToRoleAsync(user, role);
        if (!result.Succeeded || !(await users.UpdateSecurityStampAsync(user)).Succeeded) throw AccountChanged();
        var now = clock.GetUtcNow();
        state.RecordAcademicAccountChange(now);
        await AuthorizationEpochs.AdvanceAsync(db, [id], ct);
        db.Set<GovernanceAuditLog>().Add(new(admin, "academic.teacher.authoring", "Account", id, now, state.Rev,
            new { role, grantedBefore = exists, grantedAfter = input.CanCreateCourses.Value }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<Actor> RequireAccountAdminAsync(Guid id, CancellationToken ct)
    {
        var actor = await identity.GetActorAsync(id, ct);
        if (actor?.AccountKind != "Admin" || !actor.Has(Permissions.AdminAccess) || !actor.Has(Permissions.AssignRoles))
            throw new UseCaseException(403, "academic.account_admin_forbidden", "Bạn không có quyền quản trị tài khoản.");
        return actor;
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

    public async Task PublishAnnouncementAsync(Guid admin, AnnouncementInput input, CancellationToken ct)
    {
        var announcement = input.Announcement?.Trim();
        if (announcement is null || announcement.Length > 400) throw AcademicStudy.Invalid("Thông báo tối đa 400 ký tự.");
        await using var transaction = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var site = await db.Set<AcademicSite>().FindAsync([1], ct) ?? throw AcademicStudy.Missing();
        if (site.Announcement == announcement) return;
        db.Set<GovernanceAuditLog>().Add(new(admin, "academic.site.announcement", "AcademicSite", Guid.Empty,
            clock.GetUtcNow(), Guid.NewGuid(), new { before = site.Announcement, after = announcement }));
        site.Announcement = announcement;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public sealed record CourseEdit(Guid Revision, string Action, string? Title, string? Summary,
        string? Objective, Guid? LessonId, Guid? BlockId, string? Prompt, string? Answer,
        string? Level, int? PriceVnd, IReadOnlyList<string>? Topics, bool RequiresAcknowledgment = false, Guid? SectionId = null);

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
                    db.RemoveRange(course.Lessons.SelectMany(lesson => lesson.Blocks).Select(block => block.Video).OfType<VideoAttachment>());
                    db.RemoveRange(course.Contributors);
                    db.RemoveRange(course.Lessons);
                    db.Remove(course);
                    break;
                case "delete-lesson" when input.LessonId is Guid lesson:
                    var removedLesson = course.RemoveLesson(lesson, revision);
                    db.RemoveRange(removedLesson.Blocks.Select(block => block.Video).OfType<VideoAttachment>());
                    db.Remove(removedLesson);
                    break;
                case "delete-section" when input.SectionId is Guid section:
                    db.Remove(course.RemoveEmptySection(section, revision));
                    break;
                case "delete-exercise" when input.LessonId is Guid lesson && input.BlockId is Guid block:
                    db.Remove(course.RemoveExercise(lesson, block, revision));
                    break;
                case "edit-exercise" when input.LessonId is Guid lesson && input.BlockId is Guid block:
                    course.EditTypingExercise(lesson, block, input.Prompt ?? "", input.Answer ?? "", revision);
                    break;
                case "edit-instruction" when input.LessonId is Guid lesson && input.BlockId is Guid block:
                    course.EditInstructionBlock(lesson, block, input.Prompt ?? "", input.RequiresAcknowledgment, revision);
                    break;
                case "delete-instruction" when input.LessonId is Guid lesson && input.BlockId is Guid block:
                    var removed = course.RemoveInstructionBlock(lesson, block, revision);
                    if (removed.Video is { } video) db.Remove(video);
                    db.Remove(removed);
                    break;
                default:
                    throw AcademicStudy.Invalid("Không thể thực hiện thao tác này trên bản nháp.");
            }
        }
        catch (DomainException error)
        {
            var status = error.Code is "content.not_found" ? 404 : error.Code is "content.section_not_empty" ? 409 : 400;
            throw new UseCaseException(status, error.Code, error.Message);
        }
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            throw new UseCaseException(409, "academic.course_changed", "Khóa học đã thay đổi. Hãy tải lại.");
        }
    }

    private static bool MatchesAssignment(AcademicStudy.StudyActivity session, AcademicAssignment assignment) =>
        !session.IsRetry && session.LearnerId == assignment.LearnerId &&
        session.ActivityId is { } id && AcademicCatalog.StudyKey(id) == AcademicCatalog.StudyKey(assignment.ActivityId) &&
        session.StartedAt >= assignment.AssignedAt &&
        (session.CourseVersionId is null || session.CourseVersionId == assignment.CourseVersionId);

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
        var matches = activity.Where(session => MatchesAssignment(session, row) &&
            (!row.RevokedAt.HasValue || (session.CompletedAt ?? session.UpdatedAt) < row.RevokedAt)).ToArray();
        var first = matches.Where(session => session.CompletedAt.HasValue).MinBy(session => session.CompletedAt);
        var best = matches.Where(session => session.CompletedAt.HasValue).Select(session => session.Percent).DefaultIfEmpty().Max();
        var status = row.RevokedAt.HasValue ? "Revoked" : first is not null ? (first.CompletedAt <= row.DueAt ? "OnTime" : "Late") :
            row.DueAt < now ? "Overdue" : matches.Any(session => session.Status == "InProgress") ? "InProgress" : "Pending";
        return new(row.Id, row.CourseVersionId, row.AuthorId, row.LearnerId, row.Title, row.Instructions,
            row.ActivityId, row.AssignedAt, row.DueAt, course, status, best, first is not null && first.CompletedAt <= row.DueAt,
            best is { } percent && row.PassPercent.HasValue ? percent >= row.PassPercent.Value : best == 0 ? false : null,
            row.LessonId is Guid lessonId ? $"khoa-hoc/{row.CourseVersionId:D}/{lessonId:D}" : row.ActivityId,
            row.PassPercent, row.Revision, row.RevokedAt, row.Feedback, first?.CompletedAt);
    }

    public sealed record AssignmentView(Guid Id, Guid CourseVersionId, Guid AuthorId, Guid LearnerId, string Title,
        string Instructions, string ActivityId, DateTimeOffset AssignedAt, DateTimeOffset DueAt, string? Course, string Status,
        decimal? Percent, bool CompletedOnTime, bool? Passed, string LaunchPath, decimal? PassPercent, Guid? Revision,
        DateTimeOffset? RevokedAt, string? Feedback, DateTimeOffset? SubmittedAt);

    private static UseCaseException AccountChanged() =>
        new(409, "academic.account_changed", "Tài khoản đã thay đổi. Hãy tải lại và thử lại.");
}
