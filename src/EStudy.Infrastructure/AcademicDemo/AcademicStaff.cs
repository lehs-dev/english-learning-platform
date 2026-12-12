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

public sealed partial class AcademicStaff(StudyDbContext db,
    UserManager<IdentityUser<Guid>> users, ICourseRepository courses, TimeProvider clock,
    IAcademicTeacherDecisions teacherDecisions, IIdentityAccess identity)
{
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
                          select new
                          {
                              TeacherId = account.UserId,
                              Name = account.DisplayName,
                              course.Id,
                              course.Title,
                              course.Level
                          }).ToListAsync(ct);
        var teacherIds = rows.Select(row => row.TeacherId).Distinct().ToArray();
        var applications = await (from link in db.Set<TeacherAccountLink>().AsNoTracking()
                                  join application in db.Set<TeacherApplication>().AsNoTracking() on link.LearnerId equals application.ApplicantLearnerId
                                  where teacherIds.Contains(link.TeacherId) && application.Status == TeacherApplicationStatus.Approved
                                  orderby application.DecidedAt descending, application.Id
                                  select new
                                  {
                                      link.TeacherId,
                                      application.Form.Bio,
                                      application.Form.TeachingExperience,
                                      application.Form.QualificationSummary
                                  }).ToArrayAsync(ct);
        var applicantProfiles = applications.GroupBy(row => row.TeacherId).ToDictionary(group => group.Key, group => group.First());
        var approvedProfiles = await (from profile in TeacherAccessQuery.VisibleProfiles(db, academicProfile: true)
                                      join snapshot in db.Set<TeacherProfileSnapshot>().AsNoTracking() on profile.ApprovedSnapshotId equals (Guid?)snapshot.Id
                                      where teacherIds.Contains(profile.TeacherId) && snapshot.Outcome == TeacherProfileStatus.Approved
                                      select new
                                      {
                                          profile.TeacherId,
                                          snapshot.DisplayName,
                                          snapshot.Introduction,
                                          snapshot.Specialties,
                                          snapshot.Experience,
                                          snapshot.Levels,
                                          snapshot.Qualifications,
                                          snapshot.ProfileId,
                                          snapshot.AvatarId
                                      }).ToDictionaryAsync(row => row.TeacherId, ct);
        var managedProfiles = (await db.Set<TeacherPublicProfile>().AsNoTracking().Where(profile => teacherIds.Contains(profile.TeacherId))
            .Select(profile => profile.TeacherId).ToArrayAsync(ct)).ToHashSet();
        return rows.GroupBy(row => (row.TeacherId, row.Name)).Select(group =>
        {
            var profile = approvedProfiles.GetValueOrDefault(group.Key.TeacherId);
            var application = profile is null && managedProfiles.Contains(group.Key.TeacherId) ? null :
                applicantProfiles.GetValueOrDefault(group.Key.TeacherId);
            return new
            {
                id = group.Key.TeacherId,
                name = profile?.DisplayName ?? group.Key.Name,
                introduction = profile?.Introduction ?? application?.Bio,
                experience = profile?.Experience ?? application?.TeachingExperience,
                specialties = profile?.Specialties,
                qualifications = profile?.Qualifications ?? application?.QualificationSummary,
                avatarUrl = profile?.AvatarId is null ? null : $"/api/v1/catalog/teachers/{profile.ProfileId:D}/avatar",
                levels = profile?.Levels.Split('|', StringSplitOptions.RemoveEmptyEntries) ?? [],
                courses = group.Select(course => new { course.Id, course.Title, level = course.Level.ToString() })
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
                                        enrollment.Id,
                                        versionId = version.Id,
                                        courseTitle = version.Title,
                                        learnerId = account.UserId,
                                        name = account.DisplayName,
                                        status = enrollment.Status.ToString(),
                                        enrollment.EnrolledAt,
                                        totalLessons = version.Lessons.Count,
                                        lastActivity = db.Sessions.Where(s => s.EnrollmentId == enrollment.Id)
                                            .Max(s => (DateTimeOffset?)s.UpdatedAt),
                                        completed = db.Sessions.Count(s => s.EnrollmentId == enrollment.Id &&
                                            s.Status == SessionStatus.Completed)
                                    }).ToListAsync(ct);
        var enrollmentIds = enrollmentRows.Select(row => row.Id).ToArray();
        var firstCompletions = await LessonCompletions(db.Enrollments.AsNoTracking().Where(enrollment =>
            enrollmentIds.Contains(enrollment.Id))).ToArrayAsync(ct);
        var completedByEnrollment = firstCompletions.ToLookup(row => row.EnrollmentId);
        var quizScores = await (from attempt in db.Set<AnswerSubmission>().AsNoTracking()
                                join session in db.Sessions.AsNoTracking() on attempt.SessionId equals session.Id
                                where enrollmentIds.Contains(session.EnrollmentId) && attempt.EvaluatorVersion == QuizExercise.Version &&
                                    (session.Mode != SessionMode.Test || session.Status == SessionStatus.Completed)
                                group attempt by session.EnrollmentId into grouped
                                select new
                                {
                                    id = grouped.Key,
                                    score = grouped.Max(attempt => 100m * attempt.EarnedPoints / attempt.MaxPoints)
                                })
            .ToDictionaryAsync(row => row.id, row => row.score, ct);
        var roster = enrollmentRows.Select(row =>
        {
            var completions = completedByEnrollment[row.Id];
            var completedLessons = completions.Count();
            return new
            {
                row.Id,
                row.versionId,
                row.courseTitle,
                row.learnerId,
                row.name,
                row.status,
                row.EnrolledAt,
                row.lastActivity,
                row.completed,
                row.totalLessons,
                completedLessons,
                completedAt = row.totalLessons > 0 && completedLessons >= row.totalLessons
                    ? completions.Max(completion => completion.FirstCompletedAt) : (DateTimeOffset?)null,
                bestQuizPercent = quizScores.TryGetValue(row.Id, out var score) ? score : (decimal?)null
            };
        }).ToArray();
        var since = clock.GetUtcNow().AddDays(-30);
        var learners = roster.DistinctBy(row => row.learnerId).ToDictionary(row => row.learnerId, row => row.name);
        var learnerIds = learners.Keys.ToArray();
        var levels = await db.LearningProfiles.AsNoTracking().Where(row => learnerIds.Contains(row.UserId))
            .GroupBy(row => row.Level).Select(group => new { level = group.Key, count = group.Count() }).ToListAsync(ct);
        var recent = await AcademicStudy.CourseActivityAsync(db, since, teacher, ct);
        var graded = recent.Where(row => row.Percent.HasValue).ToArray();
        return new
        {
            roster,
            learnerCount = learners.Count,
            enrollmentCount = roster.Length,
            completedCourseEnrollments = roster.Count(row => row.completedAt.HasValue),
            enrollmentStatuses = roster.GroupBy(row => row.status).Select(group => new { status = group.Key, count = group.Count() }),
            levels = levels.Select(level => new { level = level.level.ToString(), level.count }),
            scoredSessions = graded.Length,
            averageScore = graded.Length == 0 ? (decimal?)null : graded.Average(row => row.Percent),
            recentActivity = Recent(recent, learners),
            canCreateCourses = actor.Has(Permissions.Create),
            courseCount = await versions.CountAsync(ct),
            publishedCourseCount = await PublishedCourses.CountAsync(v => v.AuthorId == teacher, ct)
        };
    }

    public async Task<object> AdminDashboardAsync(Actor actor, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var accounts = await (from state in db.AccountStates.AsNoTracking()
                              join user in db.Users.AsNoTracking() on state.UserId equals user.Id
                              orderby state.AccountKind, state.DisplayName
                              select new
                              {
                                  id = user.Id,
                                  user.Email,
                                  name = state.DisplayName,
                                  kind = state.AccountKind,
                                  state.IsSuspended,
                                  revision = state.Rev,
                                  state.ActivationState,
                                  createdAt = db.Set<TeacherActivationGrant>().Where(grant => grant.TeacherId == state.UserId)
                                      .Min(grant => (DateTimeOffset?)grant.IssuedAt) ?? state.ActivatedAt,
                                  user.AccessFailedCount,
                                  isLocked = user.LockoutEnabled && user.LockoutEnd > now,
                                  teacherLinkUnavailable = db.Set<TeacherAccountLink>().Any(link => link.LearnerId == state.UserId) ||
                                      db.Set<TeacherApplication>().Any(application => application.ApplicantLearnerId == state.UserId &&
                                          (application.Status == TeacherApplicationStatus.Pending || application.Status == TeacherApplicationStatus.Approved)),
                                  canCreateCourses = db.UserRoles.Any(link => link.UserId == user.Id &&
                                      db.Roles.Any(role => role.Id == link.RoleId &&
                                          (role.Name == AcademicBootstrap.CreatorRole || role.Name == TeacherPartnershipStore.TeacherRole)))
                              })
            .ToListAsync(ct);
        var applications = await db.Set<TeacherApplication>().AsNoTracking()
            .OrderByDescending(a => a.SubmittedAt).Select(a => new
            {
                a.Id,
                name = a.Form.FullName,
                a.Form.Bio,
                a.Form.TeachingExperience,
                a.Form.Motivation,
                a.Form.QualificationSummary,
                status = a.Status.ToString(),
                revision = a.Rev,
                a.DecisionReason,
                needsProvisioning = a.Status == TeacherApplicationStatus.Approved &&
                    !db.Set<TeacherDecisionReceipt>().Any(receipt => receipt.ApplicationId == a.Id) &&
                    !db.Set<TeacherAccountLink>().Any(link => link.LearnerId == a.ApplicantLearnerId)
            }).ToListAsync(ct);
        var since = clock.GetUtcNow().AddDays(-30);
        var selfStudy = await AcademicStudy.SelfStudyActivityAsync(db, since, null, ct);
        var courseActivity = await AcademicStudy.CourseActivityAsync(db, since, null, ct);
        var recent = selfStudy.Concat(courseActivity).ToArray();
        var names = accounts.ToDictionary(row => row.id, row => row.name);
        var courseStates = await AdminCourses.Select(course => course.Status).ToArrayAsync(ct);
        var courseStatuses = courseStates.GroupBy(state => state).Select(group => new { status = group.Key, count = group.Count() }).ToArray();
        return new
        {
            accounts,
            applications,
            canManageAccounts = actor.Has(Permissions.AssignRoles),
            canManageDemoAdminStatus = actor.Has(Permissions.AssignRoles) && !await ControlledGovernanceBootstrap.IsInitializedAsync(db, ct),
            courses = courseStates.Length,
            published = courseStatuses.SingleOrDefault(row => row.status == "Published")?.count ?? 0,
            pending = courseStatuses.SingleOrDefault(row => row.status == "InReview")?.count ?? 0,
            accountKinds = accounts.GroupBy(row => row.kind).Select(group => new { kind = group.Key, count = group.Count() }),
            courseStatuses,
            applicationStatuses = applications.GroupBy(row => row.status).Select(group => new { status = group.Key, count = group.Count() }),
            enrollments = await db.Enrollments.CountAsync(ct),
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
        if (id == admin)
            throw new UseCaseException(403, "identity.self_management", "Bạn không thể tự đổi trạng thái tài khoản.");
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
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded)
            throw AccountChanged();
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
        if (state is not { AccountKind: "Teacher", ActivationState: "Active", IsSuspended: false })
            throw AcademicStudy.Missing();
        if (state.Rev != input.Revision)
            throw AccountChanged();
        var user = await users.FindByIdAsync(id.ToString()) ?? throw AcademicStudy.Missing();
        var role = await db.Set<TeacherDecisionReceipt>().AnyAsync(row => row.TeacherId == id, ct)
            ? TeacherPartnershipStore.TeacherRole : AcademicBootstrap.CreatorRole;
        var exists = await users.IsInRoleAsync(user, role);
        if (exists == input.CanCreateCourses)
            return;
        var result = exists ? await users.RemoveFromRoleAsync(user, role) : await users.AddToRoleAsync(user, role);
        if (!result.Succeeded || !(await users.UpdateSecurityStampAsync(user)).Succeeded)
            throw AccountChanged();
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
        if (announcement is null || announcement.Length > 400)
            throw AcademicStudy.Invalid("Thông báo tối đa 400 ký tự.");
        await using var transaction = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var site = await db.Set<AcademicSite>().FindAsync([1], ct) ?? throw AcademicStudy.Missing();
        if (site.Announcement == announcement)
            return;
        db.Set<GovernanceAuditLog>().Add(new(admin, "academic.site.announcement", "AcademicSite", Guid.Empty,
            clock.GetUtcNow(), Guid.NewGuid(), new { before = site.Announcement, after = announcement }));
        site.Announcement = announcement;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public sealed record CourseEdit(Guid Revision, string Action, string? Title, string? Summary,
        string? Objective, Guid? LessonId, Guid? BlockId, string? Prompt, string? Answer,
        string? Level, IReadOnlyList<string>? Topics, bool RequiresAcknowledgment = false, Guid? SectionId = null);

    public async Task EditDraftAsync(Actor teacher, Guid id, CourseEdit input, CancellationToken ct)
    {
        if (!teacher.Has(Permissions.Create))
            throw new UseCaseException(403, "access.denied", "Thiếu quyền soạn khóa học.");
        var course = await courses.FindAsync(id, ct);
        if (course is null || course.AuthorId != teacher.Id)
            throw AcademicStudy.Missing();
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
                            if (topics.Length != ids.Length)
                                throw AcademicStudy.Invalid("Danh mục chủ đề chưa sẵn sàng.");
                        }
                        course.EditDetails(input.Title ?? "", input.Summary, input.Objective, revision, level, topics: topics);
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
                    if (removed.Video is { } video)
                        db.Remove(video);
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
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new UseCaseException(409, "academic.course_changed", "Khóa học đã thay đổi. Hãy tải lại.");
        }
    }

    private static object[] Recent(IEnumerable<AcademicStudy.StudyActivity> activity, IReadOnlyDictionary<Guid, string> names) =>
        ProjectActivity(activity, names, 8);

    private static object[] ProjectActivity(IEnumerable<AcademicStudy.StudyActivity> activity,
        IReadOnlyDictionary<Guid, string> names, int limit) =>
        activity.OrderByDescending(row => row.UpdatedAt).ThenBy(row => row.Id).Take(limit).Select(row => (object)new
        {
            row.Id,
            name = names.GetValueOrDefault(row.LearnerId),
            row.Title,
            row.Module,
            row.Status,
            row.UpdatedAt,
            row.CompletedAt,
            row.Percent
        }).ToArray();

    private static UseCaseException AccountChanged() =>
        new(409, "academic.account_changed", "Tài khoản đã thay đổi. Hãy tải lại và thử lại.");
}
