using System.Security.Claims;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.AcademicDemo;
using Microsoft.EntityFrameworkCore;

internal static class AcademicEndpoints
{
    internal static void MapAcademicDemo(this RouteGroupBuilder api)
    {
        api.MapAcademicDiscussions();
        api.MapPost("/auth/demo-register", async (AcademicAccounts.Registration input, AcademicAccounts service, CancellationToken ct) =>
        {
            await service.RegisterAsync(input, ct);
            return Results.NoContent();
        }).RequireRateLimiting("registration");
        api.MapPost("/auth/demo-login", async (AcademicAccounts.Credentials input, AcademicAccounts service, CancellationToken ct) =>
        {
            await service.LoginAsync(input, ct);
            return Results.NoContent();
        }).RequireRateLimiting("credentials");
        api.MapPost("/auth/demo-trial", async (AcademicAccounts service, CancellationToken ct) =>
        {
            await service.LoginTrialAsync(ct);
            return Results.NoContent();
        }).RequireRateLimiting("credentials");
        api.MapGet("/auth/demo-account", async (HttpContext http, AcademicAccounts service, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return http.User.Identity?.IsAuthenticated == true
                ? Results.Ok(await service.AccountAsync(AccountId(http), ct)) : Results.NoContent();
        });
        api.MapGet("/catalog/demo-site", async (AcademicStaff staff, CancellationToken ct) =>
            new { announcement = await staff.AnnouncementAsync(ct) });
        api.MapGet("/catalog/demo-teachers", (AcademicStaff staff, CancellationToken ct) => staff.TeacherDirectoryAsync(ct));

        var learner = api.MapGroup("/demo").RequireAuthorization();
        Guard(learner, "Learner");
        learner.MapGet("/home", (HttpContext http, AcademicStudy study, CancellationToken ct) =>
            study.DashboardAsync(AccountId(http), ct));
        learner.MapGet("/dictionary", (string? q, string? language, AcademicVocabulary vocabulary, CancellationToken ct) =>
            vocabulary.DictionaryAsync(q, language, ct));
        learner.MapPost("/speech", async (AcademicSpeech.Input input, CancellationToken ct) =>
            Results.File(await AcademicSpeech.SynthesizeAsync(input, ct), "audio/wav"))
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(32 * 1024))
            .RequireRateLimiting("demo-speech");
        learner.MapGet("/study-materials", (HttpContext http, string? module, AcademicMaterials materials, CancellationToken ct) =>
            materials.LearnerLessonsAsync(AccountId(http), module, ct));
        learner.MapGet("/vocabulary", (string? bank, string? level, string? topic, string? q, string? language, int? page,
            AcademicVocabulary vocabulary, CancellationToken ct) => vocabulary.PageAsync(bank, level, topic, q, language, page ?? 1, ct));
        learner.MapGet("/vocabulary/overview", (HttpContext http, AcademicStudy study, CancellationToken ct) =>
            study.VocabularyOverviewAsync(AccountId(http), ct));
        learner.MapGet("/curriculum-vocabulary/{groupId:guid}", (Guid groupId, HttpContext http,
            AcademicStudy study, CancellationToken ct) => study.CurriculumVocabularyAsync(AccountId(http), groupId, ct));
        learner.MapGet("/assignments", (HttpContext http, AcademicStaff staff, CancellationToken ct) =>
            staff.AssignmentsAsync(AccountId(http), ct));
        learner.MapPost("/profile", async (HttpContext http, AcademicStudy.Preferences input, AcademicStudy study, CancellationToken ct) =>
        {
            await study.SavePreferencesAsync(AccountId(http), input, ct);
            return Results.NoContent();
        });
        learner.MapGet("/profile/avatar", async (HttpContext http, AcademicStudy study, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "private, no-store";
            http.Response.Headers["X-Content-Type-Options"] = "nosniff";
            var content = await study.ReadAvatarAsync(AccountId(http), ct);
            return content is null ? Results.NoContent() : Results.File(content, "image/png");
        });
        learner.MapPost("/profile/avatar", async (Guid expectedAccountId, Guid? expectedRevision, HttpContext http,
            AcademicStudy study, CancellationToken ct) =>
        {
            await study.UploadAvatarAsync(AccountId(http), new(expectedAccountId, expectedRevision), http.Request.ContentType,
                http.Request.ContentLength, http.Request.Body, ct);
            return Results.NoContent();
        });
        learner.MapPost("/profile/avatar/remove", async (HttpContext http, AcademicStudy.AvatarChange input,
            AcademicStudy study, CancellationToken ct) =>
        {
            await study.RemoveAvatarAsync(AccountId(http), input, ct);
            return Results.NoContent();
        });
        learner.MapPost("/check-in", async (HttpContext http, AcademicStudy study, CancellationToken ct) =>
        {
            await study.CheckInAsync(AccountId(http), ct);
            return Results.NoContent();
        });
        learner.MapPost("/bank", async (HttpContext http, AcademicStudy.BankInput input, AcademicStudy study, CancellationToken ct) =>
        {
            await study.SaveBankAsync(AccountId(http), input, ct);
            return Results.NoContent();
        });
        learner.MapPost("/sessions", (HttpContext http, AcademicStudy.StartInput input, AcademicStudy study, CancellationToken ct) =>
            study.StartAsync(AccountId(http), input, ct));
        learner.MapPost("/sessions/{id:guid}", (Guid id, HttpContext http, AcademicStudy.SessionInput input,
            AcademicStudy study, CancellationToken ct) => study.UpdateAsync(AccountId(http), id, input, ct));
        learner.MapGet("/history/{id:guid}", (Guid id, HttpContext http, AcademicStudy study, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "private, no-store";
            return study.HistoryDetailAsync(AccountId(http), id, ct);
        });
        learner.MapGet("/history", (HttpContext http, int? page, int? pageSize, bool? details, string? module,
            string? scope, string? activity, string? mode, AcademicStudy study, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "private, no-store";
            return study.HistoryAsync(AccountId(http), page ?? 1, pageSize ?? 20, details == true, module, scope, activity, mode, ct);
        });

        var teacher = api.MapGroup("/teacher/demo").RequireAuthorization();
        Guard(teacher, "Teacher");
        teacher.MapGet("", (HttpContext http, AcademicStaff staff, CancellationToken ct) =>
            staff.TeacherDashboardAsync((Actor)http.Items[typeof(Actor)]!, ct));
        teacher.MapGet("/report", (HttpContext http, DateOnly? start, DateOnly? end, Guid? courseVersionId, Guid? lessonId, string? courseStatus,
            AcademicStaff staff, CancellationToken ct) =>
            staff.TeacherReportAsync((Actor)http.Items[typeof(Actor)]!, start, end, courseVersionId, lessonId,
                courseStatus, ct));
        teacher.MapGet("/questions", (HttpContext http, string? q, string? level, string? skill, string? topic,
            bool? archived, int? page, AcademicQuestionBank bank, CancellationToken ct) => bank.ListAsync(
            (Actor)http.Items[typeof(Actor)]!, q, level, skill, topic, archived ?? false, page ?? 1, ct));
        teacher.MapPost("/questions", (HttpContext http, AcademicQuestionBank.QuestionInput input, AcademicQuestionBank bank, CancellationToken ct) =>
            bank.SaveAsync((Actor)http.Items[typeof(Actor)]!, null, input, ct));
        teacher.MapPost("/questions/{id:guid}", (Guid id, HttpContext http, AcademicQuestionBank.QuestionInput input,
            AcademicQuestionBank bank, CancellationToken ct) => bank.SaveAsync((Actor)http.Items[typeof(Actor)]!, id, input, ct));
        teacher.MapPost("/questions/{id:guid}/clone", (Guid id, HttpContext http, AcademicQuestionBank.QuestionCommand input,
            AcademicQuestionBank bank, CancellationToken ct) => bank.CloneAsync((Actor)http.Items[typeof(Actor)]!, id, input, ct));
        teacher.MapPost("/questions/{id:guid}/archive", async (Guid id, HttpContext http, AcademicQuestionBank.QuestionCommand input,
            AcademicQuestionBank bank, CancellationToken ct) =>
        {
            await bank.ArchiveAsync((Actor)http.Items[typeof(Actor)]!, id, input, ct);
            return Results.NoContent();
        });
        teacher.MapPost("/courses/{versionId:guid}/lessons/{lessonId:guid}/quiz", (Guid versionId, Guid lessonId, HttpContext http,
            AcademicQuestionBank.QuizInput input, AcademicQuestionBank bank, CancellationToken ct) =>
            bank.SaveQuizAsync((Actor)http.Items[typeof(Actor)]!, versionId, lessonId, null, input, ct));
        teacher.MapPost("/courses/{versionId:guid}/lessons/{lessonId:guid}/quiz/{blockId:guid}", (Guid versionId, Guid lessonId,
            Guid blockId, HttpContext http, AcademicQuestionBank.QuizInput input, AcademicQuestionBank bank, CancellationToken ct) =>
            bank.SaveQuizAsync((Actor)http.Items[typeof(Actor)]!, versionId, lessonId, blockId, input, ct));
        teacher.MapPost("/assignments", async (HttpContext http, AcademicStaff.AssignmentInput input,
            AcademicStaff staff, CancellationToken ct) =>
        {
            if (!((Actor)http.Items[typeof(Actor)]!).Has(Permissions.Create)) return Results.Forbid();
            await staff.CreateAssignmentAsync(AccountId(http), input, ct);
            return Results.NoContent();
        });
        teacher.MapPost("/assignments/batch", async (HttpContext http, AcademicStaff.BatchAssignmentInput input,
            AcademicStaff staff, CancellationToken ct) =>
        {
            await staff.CreateAssignmentsAsync((Actor)http.Items[typeof(Actor)]!, input, ct);
            return Results.NoContent();
        });
        teacher.MapPost("/assignments/{id:guid}", async (Guid id, HttpContext http, AcademicStaff.ChangeAssignmentInput input,
            AcademicStaff staff, CancellationToken ct) =>
        {
            await staff.ChangeAssignmentAsync((Actor)http.Items[typeof(Actor)]!, id, input, ct);
            return Results.NoContent();
        });

        teacher.MapPost("/profile", async (HttpContext http, AcademicAccounts.DisplayNameInput input,
            AcademicAccounts accounts, CancellationToken ct) =>
        {
            await accounts.RenameAsync(AccountId(http), input, ct);
            return Results.NoContent();
        });
        teacher.MapPost("/courses/{id:guid}", async (Guid id, HttpContext http, AcademicStaff.CourseEdit input,
            AcademicStaff staff, IIdentityAccess identity, CancellationToken ct) =>
        {
            await staff.EditDraftAsync((await identity.GetActorAsync(AccountId(http), ct))!, id, input, ct);
            return Results.NoContent();
        });

        var admin = api.MapGroup("/admin/demo").RequireAuthorization();
        Guard(admin, "Admin");
        admin.MapGet("", (HttpContext http, AcademicStaff staff, CancellationToken ct) =>
            staff.AdminDashboardAsync((Actor)http.Items[typeof(Actor)]!, ct));
        admin.MapGet("/courses", (HttpContext http, string? q, string? status, DateOnly? start, DateOnly? end,
            string? sort, int? page, AcademicStaff staff, CancellationToken ct) => ReportReader(http)
            ? staff.AdminCourseRecordsAsync(q, status, start, end, sort, page ?? 1, ct) : throw ReportDenied());
        admin.MapGet("/enrollments", (HttpContext http, string? q, string? status, string? source, DateOnly? start,
            DateOnly? end, string? sort, int? page, AcademicStaff staff, CancellationToken ct) => ReportReader(http)
            ? staff.AdminEnrollmentRecordsAsync(q, status, source, start, end, sort, page ?? 1, ct) : throw ReportDenied());
        admin.MapGet("/analytics", (HttpContext http, int? days, AcademicAdminReports reports, CancellationToken ct) =>
            ReportReader(http) ? reports.AnalyticsAsync(days ?? 7, ct) : throw ReportDenied());
        admin.MapGet("/audit", (HttpContext http, string? action, Guid? targetId, DateOnly? day, int? page,
            AcademicAdminReports reports, CancellationToken ct) => ReportReader(http)
            ? reports.ReadAuditAsync(action, targetId, day, page ?? 1, ct) : throw ReportDenied());
        admin.MapPost("/users", (HttpContext http, AcademicAccounts.AdminAccountInput input,
            AcademicAccounts accounts, CancellationToken ct) => accounts.AdminCreateAsync(AccountId(http), input, ct));
        admin.MapPost("/users/{id:guid}/unlock", async (Guid id, HttpContext http, AcademicAccounts.UnlockInput input,
            AcademicAccounts accounts, CancellationToken ct) =>
        {
            await accounts.UnlockAsync(AccountId(http), id, input, ct);
            return Results.NoContent();
        });
        admin.MapPost("/users/{id:guid}/teacher-activation", async (Guid id, TeacherReissueInput input,
            IAcademicTeacherDecisions decisions, CancellationToken ct) =>
        {
            await decisions.ReissueAcademicAsync(id, input, ct);
            return Results.NoContent();
        });
        admin.MapPost("/users/{id:guid}/suspension", async (Guid id, HttpContext http, AcademicStaff.SuspensionInput input,
            AcademicStaff staff, CancellationToken ct) =>
        {
            await staff.SuspendAsync(AccountId(http), id, input, ct);
            return Results.NoContent();
        });
        admin.MapPost("/profile", async (HttpContext http, AcademicAccounts.DisplayNameInput input,
            AcademicAccounts accounts, CancellationToken ct) =>
        {
            await accounts.RenameAsync(AccountId(http), input, ct);
            return Results.NoContent();
        });
        admin.MapPost("/users/{id:guid}/role", async (Guid id, HttpContext http, AcademicStaff.RoleInput input,
            AcademicStaff staff, CancellationToken ct) =>
        {
            if (!((Actor)http.Items[typeof(Actor)]!).Has(Permissions.AssignRoles)) return Results.Forbid();
            await staff.SetTeacherRoleAsync(AccountId(http), id, input, ct);
            return Results.NoContent();
        });
        admin.MapPost("/applications/{id:guid}", async (Guid id, HttpContext http, AcademicStaff.DecisionInput input,
            AcademicStaff staff, CancellationToken ct) =>
        {
            await staff.DecideAsync(AccountId(http), id, input, ct);
            return Results.NoContent();
        });
        admin.MapPost("/announcement", async (HttpContext http, AcademicStaff.AnnouncementInput input, AcademicStaff staff, CancellationToken ct) =>
        {
            await staff.PublishAnnouncementAsync(AccountId(http), input, ct);
            return Results.NoContent();
        });
        var materials = admin.MapGroup("/study-materials");
        materials.MapGet("", (HttpContext http, AcademicMaterials service, CancellationToken ct) =>
            service.ListAsync((Actor)http.Items[typeof(Actor)]!, ct));
        materials.MapGet("/detail", (HttpContext http, string? id, AcademicMaterials service, CancellationToken ct) =>
            service.DetailAsync((Actor)http.Items[typeof(Actor)]!, id, ct));
        materials.MapPost("/draft", (HttpContext http, AcademicMaterials.DraftInput input, AcademicMaterials service, CancellationToken ct) =>
            service.SaveDraftAsync(AccountId(http), input, ct));
        materials.MapPost("/publish", (HttpContext http, AcademicMaterials.StateInput input, AcademicMaterials service, CancellationToken ct) =>
            service.SetPublicationAsync(AccountId(http), input, false, ct));
        materials.MapPost("/archive", (HttpContext http, AcademicMaterials.StateInput input, AcademicMaterials service, CancellationToken ct) =>
            service.SetPublicationAsync(AccountId(http), input, true, ct));
    }

    private static void Guard(RouteGroupBuilder group, string kind) =>
        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var id = AccountId(http);
            var identity = http.RequestServices.GetRequiredService<IIdentityAccess>();
            var actor = await identity.GetActorAsync(id, http.RequestAborted);
            if (actor is null) return Results.Unauthorized();
            if (actor.AccountKind != kind || (kind == "Admin" && !actor.Has(Permissions.AdminAccess)))
                return Results.Forbid();
            http.Items[typeof(Actor)] = actor;
            if (http.Request.Headers.TryGetValue("X-EStudy-Account", out var expected) &&
                (!Guid.TryParse(expected.ToString(), out var expectedId) || id != expectedId))
                return Results.Conflict(new { title = "Tài khoản đã thay đổi. Hãy tải lại trang." });
            try { return await next(context); }
            catch (DbUpdateConcurrencyException)
            {
                return Results.Conflict(new { title = "Dữ liệu đã thay đổi. Hãy tải lại." });
            }
        });

    private static Guid AccountId(HttpContext http) => Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new UseCaseException(401, "academic.authentication_required", "Hãy đăng nhập lại.");

    private static bool ReportReader(HttpContext http) => ((Actor)http.Items[typeof(Actor)]!).Has(Permissions.Review);
    private static UseCaseException ReportDenied() => new(403, "academic.admin_report_forbidden", "Bạn không có quyền xem báo cáo quản trị.");
}
