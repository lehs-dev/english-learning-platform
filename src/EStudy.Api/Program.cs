using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Application.Retention;
using EStudy.Infrastructure;
using EStudy.Infrastructure.AcademicDemo;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;

var resetAcademicDemo = args.Contains("--reset-demo");
var seedAcademicDemo = args.Contains("--seed-demo");
var initialGovernance = args.Contains("--bootstrap-governance");
var upgradeGovernance = args.Contains("--upgrade-governance");
var seedLocalRoles = args.Contains("--seed-local");
var seedDemoVocabulary = args.Contains("--seed-demo-vocabulary");
var seedDemoCurriculum = args.Contains("--seed-demo-curriculum");
if (new[] { initialGovernance, upgradeGovernance, seedLocalRoles, seedDemoVocabulary, seedDemoCurriculum, resetAcademicDemo, seedAcademicDemo }.Count(enabled => enabled) > 1)
    throw new InvalidOperationException("Run one local seed command at a time.");
var builder = WebApplication.CreateBuilder(args.Where(a => a is not ("--bootstrap-governance" or "--upgrade-governance" or "--seed-local" or "--seed-demo-vocabulary" or "--seed-demo-curriculum" or "--seed-demo" or "--reset-demo")).ToArray());
if (builder.Configuration["AcademicDemo:SqlPassword"] is { Length: > 0 } sqlPassword)
{
    if (!builder.Environment.IsDevelopment() || !AcademicBootstrap.IsTarget(builder.Configuration))
        throw new InvalidOperationException("AcademicDemo:SqlPassword requires the local Development demo database.");
    var connection = new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("StudyDb"))
    {
        Password = sqlPassword
    };
    builder.Configuration["ConnectionStrings:StudyDb"] = connection.ConnectionString;
}
var academicDemo = builder.Environment.IsDevelopment() && AcademicBootstrap.IsTarget(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(new CourseTuitionPolicy(Enabled: !academicDemo));
builder.Services.AddSingleton<AcademicCatalog>();
builder.Services.AddSingleton<AcademicMaterialCatalog>();
builder.Services.AddScoped<AcademicMaterials>();
builder.Services.AddScoped<AcademicVocabulary>();
builder.Services.AddScoped<AcademicAccounts>();
builder.Services.AddScoped<AcademicStudy>();
builder.Services.AddScoped<AcademicStaff>();
builder.Services.AddScoped<AcademicDiscussions>();
builder.Services.AddScoped<AcademicQuestionBank>();
builder.Services.AddScoped<AcademicAdminReports>();
builder.Services.AddScoped<AcademicCourseReviewAssignments>();
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddAntiforgery(o => { o.HeaderName = "X-CSRF-TOKEN"; o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always; });
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = false;
    o.Events.OnSigningIn = c =>
    {
        if (c.Principal?.Identity is not ClaimsIdentity sessionIdentity)
            throw new InvalidOperationException("Authenticated Identity ticket required.");
        foreach (var claim in sessionIdentity.FindAll(MfaSessionClaim.Type).ToArray())
            sessionIdentity.RemoveClaim(claim);
        sessionIdentity.AddClaim(new Claim(MfaSessionClaim.Type, Guid.NewGuid().ToString("D")));
        var issued = c.Properties.IssuedUtc ?? TimeProvider.System.GetUtcNow();
        c.Properties.ExpiresUtc = issued + (c.Properties.IsPersistent ? TimeSpan.FromDays(30) : TimeSpan.FromHours(8));
        c.Properties.AllowRefresh = false;
        return Task.CompletedTask;
    };
    o.Events.OnValidatePrincipal = IdentitySessionValidation.ValidateAsync;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddConcurrencyLimiter("demo-speech", options => { options.PermitLimit = 2; options.QueueLimit = 0; });
    // Account-scoped request abuse limits plus transactional rolling accepted-command limits.
    o.AddPolicy("course-review", context => RateLimitPartition.GetSlidingWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new SlidingWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 10, QueueLimit = 0 }));
    o.AddPolicy("report-intake", context => RateLimitPartition.GetSlidingWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new SlidingWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 10, QueueLimit = 0 }));
    o.AddPolicy("academic-comments", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 24, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("development-upload", context => RateLimitPartition.GetConcurrencyLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new ConcurrencyLimiterOptions { PermitLimit = 2, QueueLimit = 0 }));
    o.AddPolicy("confirmation-resend", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 3, Window = TimeSpan.FromMinutes(15), QueueLimit = 0 }));
    o.AddPolicy("registration", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("confirmation", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("forgot-password", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 3, Window = TimeSpan.FromMinutes(15), QueueLimit = 0 }));
    o.AddPolicy("reset-password", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("credentials", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
var app = builder.Build();
if (seedAcademicDemo || resetAcademicDemo)
{
    await AcademicBootstrap.RunAsync(app.Services, resetAcademicDemo);
    return;
}
if (initialGovernance)
{
    if (!Guid.TryParse(builder.Configuration["GovernanceBootstrap:TargetId"], out var target))
        throw new InvalidOperationException("Set GovernanceBootstrap:TargetId.");
    await ControlledGovernanceBootstrap.RunAsync(app.Services, target,
        builder.Configuration["GovernanceBootstrap:Reason"] ?? "");
    return;
}
if (upgradeGovernance)
{
    await ControlledGovernanceUpgrade.RunAsync(app.Services, builder.Configuration["GovernanceUpgrade:Database"] ?? "",
        builder.Configuration["GovernanceUpgrade:Version"] ?? "", builder.Configuration["GovernanceUpgrade:Reason"] ?? "");
    return;
}
if (seedDemoVocabulary)
{
    await LocalDemoVocabulary.SeedAsync(app.Services);
    return;
}
if (seedDemoCurriculum)
{
    await LocalDemoCurriculum.SeedAsync(app.Services, builder.Configuration);
    return;
}
if (seedLocalRoles)
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Local bootstrap requires Development.");
    await LocalBootstrap.RunAsync(app.Services,
        builder.Configuration["LocalSeed:CreatorEmail"] ?? throw new InvalidOperationException("Set LocalSeed:CreatorEmail."),
        builder.Configuration["LocalSeed:AdminEmail"] ?? throw new InvalidOperationException("Set LocalSeed:AdminEmail."),
        builder.Configuration["LocalSeed:EmergencyAdminEmail"],
        builder.Configuration["LocalSeed:TeacherReviewAdminEmail"]);
    return;
}
// This starter is local-only until identity recovery, verification, audit and deployment controls ship.
if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("Production deployment is not enabled in this starter.");
if (academicDemo)
{
    app.Use(async (context, next) =>
    {
        var address = context.Connection.RemoteIpAddress;
        if (address?.IsIPv4MappedToIPv6 == true)
            address = address.MapToIPv4();
        if (address is null || !System.Net.IPAddress.IsLoopback(address))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        await next(context);
    });
}
app.Services.ValidateIdentityStartup();
if (builder.Configuration.GetValue<bool>("AcademicDemo:SeedOnStartup"))
    await AcademicBootstrap.RunAsync(app.Services, reset: false);
app.UseExceptionHandler(error => error.Run(async ctx =>
{
    var exception = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
    if (exception is UseCaseException ex)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = ex.Code };
        if (ex.Details is not null)
            foreach (var (key, value) in ex.Details)
                extensions[key] = value;
        await Results.Problem(statusCode: ex.Status, title: ex.Message, extensions: extensions).ExecuteAsync(ctx);
    }
    else if (exception is BadHttpRequestException badRequest)
        await Results.Problem(statusCode: badRequest.StatusCode).ExecuteAsync(ctx);
    else
        await Results.Problem(statusCode: 500, title: "Unexpected server error.").ExecuteAsync(ctx);
}));
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapOpenApi();
app.MapHealthChecks("/health/live");
var api = app.MapGroup("/api/v1");
// Validate CSRF for every unsafe API operation, including anonymous login/register.
api.AddEndpointFilter(async (context, next) =>
{
    var http = context.HttpContext;
    if (!HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method) && !HttpMethods.IsOptions(http.Request.Method))
    {
        try
        {
            await http.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(http);
        }
        catch (AntiforgeryValidationException) { return Results.Problem(statusCode: 400, title: "Invalid CSRF token."); }
    }
    // Teacher accounts are isolated from Learner resources, including direct
    // HTTP calls. Their explicit workspace/studio/auth paths remain available.
    var path = http.Request.Path;
    if (http.User.Identity?.IsAuthenticated == true &&
        !path.StartsWithSegments("/api/v1/auth") && !path.StartsWithSegments("/api/v1/teacher") &&
        !path.StartsWithSegments("/api/v1/studio") && !path.StartsWithSegments("/api/v1/catalog") &&
        !(academicDemo && path.StartsWithSegments("/api/v1/lesson-discussions")) &&
        Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentId))
    {
        var identity = http.RequestServices.GetRequiredService<IIdentityAccess>();
        if ((await identity.GetActorAsync(currentId, http.RequestAborted))?.AccountKind == "Teacher")
            throw new UseCaseException(403, "identity.teacher_workspace_only", "Teacher workspace is required.");
    }
    return await next(context);
});
if (academicDemo) api.MapAcademicDemo();
api.MapGet("/auth/csrf", (HttpContext ctx, IAntiforgery antiforgery) =>
{
    ctx.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new { token = antiforgery.GetAndStoreTokens(ctx).RequestToken });
});
api.MapPost("/auth/register", async (RegistrationInput input, RegistrationUseCases registration, CancellationToken ct) =>
{
    await registration.RegisterAsync(input, ct);
    return Results.NoContent();
}).RequireRateLimiting("registration");
api.MapPost("/auth/confirm-email", async (ConfirmEmailInput input, RegistrationUseCases registration, CancellationToken ct) =>
{
    await registration.ConfirmAsync(input.UserId, input.Token, ct);
    return Results.NoContent();
}).RequireRateLimiting("confirmation");
api.MapPost("/auth/resend-confirmation", async (ResendConfirmationInput input, RegistrationUseCases registration, CancellationToken ct) =>
{
    await registration.ResendAsync(input.Email, ct);
    return Results.NoContent();
}).RequireRateLimiting("confirmation-resend");
api.MapPost("/auth/login", async (Credentials input, IIdentityAccess identity, CancellationToken ct) =>
{
    if (!ValidCredentials(input))
        return Results.Unauthorized();
    return await identity.LoginAsync(input.Email.Trim(), input.Password, input.RememberMe, ct) ? Results.NoContent() : Results.Unauthorized();
}).RequireRateLimiting("credentials");
api.MapPost("/auth/teacher-login", async (TeacherCredentials input, TeacherPartnershipUseCases partnership, CancellationToken ct) =>
    await partnership.LoginAsync(input.Username, input.Password, ct) ? Results.NoContent() : Results.Unauthorized()).RequireRateLimiting("credentials");
api.MapPost("/auth/forgot-password", async (ForgotPasswordInput input, PasswordRecoveryUseCases recovery, CancellationToken ct) =>
{
    await recovery.RequestAsync(input.Email, ct);
    return Results.NoContent();
}).RequireRateLimiting("forgot-password");
api.MapPost("/auth/reset-password", async (PasswordResetInput input, PasswordRecoveryUseCases recovery, CancellationToken ct) =>
{
    await recovery.ResetAsync(input, ct);
    return Results.NoContent();
}).RequireRateLimiting("reset-password");
api.MapPost("/auth/logout", async (IIdentityAccess identity, IAdminMfa mfa, CancellationToken ct) => { await mfa.RevokeCurrentAsync(ct); await identity.LogoutAsync(ct); return Results.NoContent(); }).RequireAuthorization();
api.MapGet("/auth/me", async (ClaimsPrincipal principal, IIdentityAccess identity, CancellationToken ct) =>
{
    var actor = await GetActor(principal, identity, ct);
    return Results.Ok(new { actor.Id, actor.Permissions, actor.AccountKind });
}).RequireAuthorization();
var mfa = api.MapGroup("/admin/mfa").RequireAuthorization();
mfa.AddEndpointFilter(async (context, next) =>
{
    context.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(context);
});
mfa.MapGet("", (IAdminMfa service, CancellationToken ct) => service.StatusAsync(ct));
mfa.MapPost("/challenge", (AdminMfaStartInput input, IAdminMfa service, CancellationToken ct) => service.StartAsync(input, ct));
mfa.MapPost("/verify", (AdminMfaVerifyInput input, IAdminMfa service, CancellationToken ct) => service.VerifyAsync(input, ct));
mfa.MapGet("/workspace", (IAdminMfa service, CancellationToken ct) => service.RequireWorkspaceAsync(false, ct));
mfa.MapGet("/sensitive-check", (IAdminMfa service, CancellationToken ct) => service.RequireWorkspaceAsync(true, ct));
api.MapGet("/catalog", async (string? level, string? q, string? topic, int? page, Guid? teacher, bool? paid, string? skill,
    bool? excludeEnrolled, HttpContext context, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
{
    Guid? learnerId = null;
    if (excludeEnrolled == true)
    {
        context.Response.Headers.CacheControl = "private, no-store";
        if (context.User.Identity?.IsAuthenticated == true &&
            await GetActor(context.User, identity, ct) is { AccountKind: "Learner" } actor)
            learnerId = actor.Id;
    }
    var result = await useCases.CatalogAsync(level, q, page ?? 1, ct, topic, teacher, academicDemo ? null : paid, skill, learnerId);
    return academicDemo ? result with { Items = result.Items.Select(course => course with { PriceVnd = 0 }).ToArray() } : result;
});
api.MapGet("/catalog/{id:guid}", async (Guid id, string? topic, CourseUseCases useCases, CancellationToken ct) =>
{
    var preview = await useCases.PreviewAsync(id, ct, topic);
    return academicDemo ? preview with { PriceVnd = 0 } : preview;
});
var profile = api.MapGroup("/profile").RequireAuthorization();
profile.MapGet("/options", async (HttpContext context, ClaimsPrincipal principal, IIdentityAccess identity, LearningProfileUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(await useCases.OptionsAsync(await GetActor(principal, identity, ct), ct));
});
profile.MapGet("/me", async (HttpContext context, ClaimsPrincipal principal, IIdentityAccess identity, LearningProfileUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(await useCases.GetAsync(await GetActor(principal, identity, ct), ct));
});
profile.MapPost("/me", async (HttpContext context, LearningProfileInput input, ClaimsPrincipal principal, IIdentityAccess identity, LearningProfileUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(await useCases.SaveAsync(await GetActor(principal, identity, ct), input, ct));
});
var teacherApplications = api.MapGroup("/teacher-applications").RequireAuthorization();
teacherApplications.AddEndpointFilter(async (context, next) =>
{
    context.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(context);
});
teacherApplications.MapGet("/me", async (ClaimsPrincipal user, IIdentityAccess identity, TeacherApplicationUseCases useCases, CancellationToken ct) =>
    await useCases.GetAsync(await GetActor(user, identity, ct), ct));
teacherApplications.MapPost("/me", async (TeacherApplicationInput input, ClaimsPrincipal user, IIdentityAccess identity, TeacherApplicationUseCases useCases, CancellationToken ct) =>
    await useCases.SubmitAsync(await GetActor(user, identity, ct), input, ct));
var teacherReview = api.MapGroup("/admin/teacher-applications").RequireAuthorization();
teacherReview.AddEndpointFilter(async (context, next) =>
{
    context.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(context);
});
teacherReview.MapGet("", (int? page, ClaimsPrincipal user, IIdentityAccess identity, TeacherApplicationUseCases useCases, IGovernedAdminRead read, CancellationToken ct) =>
    read.ExecuteAsync(Permissions.TeacherApplicationReview, true, async () => await useCases.QueueAsync(await GetActor(user, identity, ct), page ?? 1, ct), ct));
teacherReview.MapGet("/{id:guid}", (Guid id, ClaimsPrincipal user, IIdentityAccess identity, TeacherApplicationUseCases useCases, IGovernedAdminRead read, CancellationToken ct) =>
    read.ExecuteAsync(Permissions.TeacherApplicationReview, true, async () => await useCases.DetailAsync(await GetActor(user, identity, ct), id, ct), ct));
teacherReview.MapPost("/{id:guid}/reject", (Guid id, TeacherDecisionInput input, TeacherPartnershipUseCases partnership, CancellationToken ct) =>
    partnership.DecideAsync(id, input, false, ct));
teacherReview.MapPost("/{id:guid}/approve", (Guid id, TeacherDecisionInput input, TeacherPartnershipUseCases partnership, CancellationToken ct) =>
    partnership.DecideAsync(id, input, true, ct));
var partnershipGroup = api.MapGroup("/teacher").RequireAuthorization();
partnershipGroup.AddEndpointFilter(async (context, next) =>
{
    context.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(context);
});
partnershipGroup.MapGet("/partnership", (TeacherPartnershipUseCases service, CancellationToken ct) => service.ReadAsync(ct));
partnershipGroup.MapPost("/activate", (TeacherActivationInput input, TeacherPartnershipUseCases service, CancellationToken ct) =>
    service.ActivateAsync(input, ct)).RequireRateLimiting("credentials");
partnershipGroup.MapGet("/workspace", (TeacherPartnershipUseCases service, CancellationToken ct) => service.WorkspaceAsync(ct));
partnershipGroup.MapPost("/recovery-email/start", async (TeacherRecoveryInput input, TeacherRecoveryUseCases service, CancellationToken ct) =>
{
    await service.BeginAsync(input, ct);
    return Results.NoContent();
}).RequireRateLimiting("forgot-password");
partnershipGroup.MapPost("/recovery-email/confirm", async (TeacherRecoveryConfirmInput input, TeacherRecoveryUseCases service, CancellationToken ct) =>
{
    await service.ConfirmAsync(input, ct);
    return Results.NoContent();
}).RequireRateLimiting("confirmation");
var enrollments = api.MapGroup("/enrollments").RequireAuthorization();
enrollments.MapPost("", async (EnrollInput input, ClaimsPrincipal user, IIdentityAccess identity, EnrollmentUseCases useCases, CancellationToken ct) =>
    Results.Ok(await useCases.EnrollAsync(await GetActor(user, identity, ct), input.CourseVersionId, ct, input.ExpectedAccountId)));
enrollments.MapGet("", async (ClaimsPrincipal user, IIdentityAccess identity, EnrollmentUseCases useCases, CancellationToken ct) =>
    await useCases.ListAsync(await GetActor(user, identity, ct), ct));
enrollments.MapGet("/{courseVersionId:guid}", async (Guid courseVersionId, bool? includePinned, HttpContext context, ClaimsPrincipal user,
    IIdentityAccess identity, EnrollmentUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.GetForVersionAsync(await GetActor(user, identity, ct), courseVersionId, ct, includePinned == true);
});
enrollments.MapGet("/{courseVersionId:guid}/outline", async (Guid courseVersionId, HttpContext context, ClaimsPrincipal user,
    IIdentityAccess identity, EnrollmentUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.OutlineAsync(await GetActor(user, identity, ct), courseVersionId, ct);
});
var sessions = api.MapGroup("/sessions").RequireAuthorization();
sessions.AddEndpointFilter(async (ctx, next) =>
{
    ctx.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(ctx);
});
sessions.MapPost("", async (StartSessionInput input, ClaimsPrincipal user, IIdentityAccess identity, SessionUseCases useCases, CancellationToken ct) =>
    Results.Ok(await useCases.StartAsync(await GetActor(user, identity, ct), input.EnrollmentId, input.LessonId, input.Mode, input.RequestKey, input.ForceNew, ct)));
sessions.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, IIdentityAccess identity, SessionUseCases useCases, CancellationToken ct) =>
    await useCases.GetAsync(await GetActor(user, identity, ct), id, ct));
sessions.MapPost("/{id:guid}/pause", async (Guid id, RevisionInput input, ClaimsPrincipal user, IIdentityAccess identity, SessionUseCases useCases, CancellationToken ct) =>
    await useCases.PauseAsync(await GetActor(user, identity, ct), id, input.Revision, ct));
sessions.MapPost("/{id:guid}/resume", async (Guid id, RevisionInput input, ClaimsPrincipal user, IIdentityAccess identity, SessionUseCases useCases, CancellationToken ct) =>
    await useCases.ResumeAsync(await GetActor(user, identity, ct), id, input.Revision, ct));
sessions.MapPost("/{id:guid}/answers", async (Guid id, SubmitAnswerInput input, ClaimsPrincipal user, IIdentityAccess identity, SessionUseCases useCases, CancellationToken ct) =>
    await useCases.SubmitAnswerAsync(await GetActor(user, identity, ct), id, input.ExerciseId, input.Revision, input.RequestKey, input.Answer, ct));
sessions.MapPost("/{id:guid}/exercises/{exerciseId:guid}/hint", async (Guid id, Guid exerciseId, LearningCommandInput input,
    ClaimsPrincipal user, IIdentityAccess identity, SessionUseCases useCases, CancellationToken ct) =>
    await useCases.RequestHintAsync(await GetActor(user, identity, ct), id, exerciseId, input.Revision, input.RequestKey, ct));
sessions.MapPost("/{id:guid}/exercises/{exerciseId:guid}/reveal", async (Guid id, Guid exerciseId, LearningCommandInput input,
    ClaimsPrincipal user, IIdentityAccess identity, SessionUseCases useCases, CancellationToken ct) =>
    await useCases.RevealAnswerAsync(await GetActor(user, identity, ct), id, exerciseId, input.Revision, input.RequestKey, ct));
sessions.MapPost("/{id:guid}/instructions/{blockId:guid}/acknowledge", async (Guid id, Guid blockId, LearningCommandInput input,
    ClaimsPrincipal user, IIdentityAccess identity, SessionUseCases useCases, CancellationToken ct) =>
    await useCases.AcknowledgeInstructionAsync(await GetActor(user, identity, ct), id, blockId, input.Revision, input.RequestKey, ct));
sessions.MapPost("/{id:guid}/complete", async (Guid id, LearningCommandInput input, ClaimsPrincipal user,
    IIdentityAccess identity, SessionUseCases useCases, CancellationToken ct) =>
    await useCases.CompleteAsync(await GetActor(user, identity, ct), id, input.Revision, input.RequestKey, ct));
sessions.MapGet("/{id:guid}/result", async (Guid id, ClaimsPrincipal user, IIdentityAccess identity,
    SessionUseCases useCases, CancellationToken ct) =>
    await useCases.GetResultAsync(await GetActor(user, identity, ct), id, ct));
var progress = api.MapGroup("/progress").RequireAuthorization();
progress.AddEndpointFilter(async (ctx, next) =>
{
    ctx.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(ctx);
});
progress.MapGet("", async (ClaimsPrincipal user, IIdentityAccess identity, ProgressUseCases useCases,
    CancellationToken ct, int page = 1, int pageSize = ProgressUseCases.DefaultPageSize) =>
    await useCases.EnrollmentsAsync(await GetActor(user, identity, ct), page, pageSize, ct));
progress.MapGet("/{id:guid}/lessons", async (Guid id, ClaimsPrincipal user, IIdentityAccess identity,
    ProgressUseCases useCases, CancellationToken ct, int page = 1, int pageSize = ProgressUseCases.DefaultPageSize) =>
    await useCases.LessonsAsync(await GetActor(user, identity, ct), id, page, pageSize, ct));
progress.MapGet("/{id:guid}/summary", async (Guid id, ClaimsPrincipal user, IIdentityAccess identity, ProgressUseCases useCases,
    CancellationToken ct) => await useCases.CourseSummaryAsync(await GetActor(user, identity, ct), id, ct));
progress.MapGet("/{id:guid}/activity", async (Guid id, ClaimsPrincipal user, IIdentityAccess identity,
    ProgressUseCases useCases, CancellationToken ct, int page = 1, int pageSize = ProgressUseCases.DefaultPageSize) =>
    await useCases.ActivityAsync(await GetActor(user, identity, ct), id, page, pageSize, ct));
api.MapGet("/leaderboard", async (string? period, int? page, HttpContext http, ClaimsPrincipal user, IIdentityAccess identity,
    LeaderboardUseCases useCases, CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return await useCases.GetAsync(await GetActor(user, identity, ct), period, page ?? 1, ct);
}).RequireAuthorization();

api.MapPost("/study-day/check-in", async (HttpContext context, ClaimsPrincipal user, IIdentityAccess identity,
    StudyDayCheckInInput input, StudyDayCheckInUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.CheckInAsync(await GetActor(user, identity, ct), input, ct);
}).RequireAuthorization();

var dailyPlan = api.MapGroup("/daily-plan").RequireAuthorization();
dailyPlan.AddEndpointFilter(async (context, next) =>
{
    context.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(context);
});
dailyPlan.MapGet("", async (DateOnly? date, ClaimsPrincipal user, IIdentityAccess identity, DailyPlanUseCases useCases, CancellationToken ct) =>
    await useCases.GetAsync(await GetActor(user, identity, ct), date, ct));
dailyPlan.MapPost("/materialize", async (DailyPlanInput input, ClaimsPrincipal user, IIdentityAccess identity, DailyPlanUseCases useCases, CancellationToken ct) =>
    await useCases.ChangeAsync(await GetActor(user, identity, ct), input, false, ct));
dailyPlan.MapPost("/regenerate", async (DailyPlanInput input, ClaimsPrincipal user, IIdentityAccess identity, DailyPlanUseCases useCases, CancellationToken ct) =>
    await useCases.ChangeAsync(await GetActor(user, identity, ct), input, true, ct));
dailyPlan.MapGet("/{planId:guid}/tasks/{taskId:guid}", async (Guid planId, Guid taskId, ClaimsPrincipal user, IIdentityAccess identity,
    DailyPlanUseCases useCases, CancellationToken ct) => await useCases.ResolveAsync(await GetActor(user, identity, ct), planId, taskId, ct));

api.MapGet("/learner-home", async (HttpContext context, ClaimsPrincipal user, IIdentityAccess identity,
    LearnerHomeUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.GetAsync(await GetActor(user, identity, ct), ct);
}).RequireAuthorization();
var curricula = api.MapGroup("/curricula").RequireAuthorization();
curricula.AddEndpointFilter(async (context, next) =>
{
    context.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(context);
});
curricula.MapGet("", async (string? level, int? page, ClaimsPrincipal user, IIdentityAccess identity,
    CurriculumUseCases useCases, CancellationToken ct) =>
    await useCases.ListAsync(await GetActor(user, identity, ct), level, page ?? 1, ct));
curricula.MapGet("/{versionId:guid}", async (Guid versionId, Guid? chapter, ClaimsPrincipal user, IIdentityAccess identity,
    CurriculumUseCases useCases, CancellationToken ct) =>
    await useCases.DetailAsync(await GetActor(user, identity, ct), versionId, chapter, ct));
curricula.MapGet("/{versionId:guid}/chapters/{chapterId:guid}/items/{itemId:guid}/launch",
    async (Guid versionId, Guid chapterId, Guid itemId, ClaimsPrincipal user, IIdentityAccess identity,
        CurriculumUseCases useCases, CancellationToken ct) =>
        await useCases.ResolveLaunchAsync(await GetActor(user, identity, ct), versionId, chapterId, itemId, ct));
api.MapPost("/curriculum-enrollments", async (PathSelectionInput input, HttpContext context, ClaimsPrincipal user,
    IIdentityAccess identity, CurriculumUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.SelectAsync(await GetActor(user, identity, ct), input.VersionId, input.ExpectedAccountId, input.ExpectedSelectionId, ct);
}).RequireAuthorization();
var vocabulary = api.MapGroup("/vocabulary").RequireAuthorization();
vocabulary.MapGet("/entries", async (HttpContext context, string? q, int? page, ClaimsPrincipal user, IIdentityAccess identity, VocabularyUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.EntriesAsync(await GetActor(user, identity, ct), q, page ?? 1, ct);
});
vocabulary.MapGet("/entries/{entryId:guid}", async (HttpContext context, Guid entryId, ClaimsPrincipal user, IIdentityAccess identity, VocabularyUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.EntryAsync(await GetActor(user, identity, ct), entryId, ct);
});
vocabulary.MapGet("", async (HttpContext context, int? page, ClaimsPrincipal user, IIdentityAccess identity, VocabularyUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.BankAsync(await GetActor(user, identity, ct), page ?? 1, ct);
});
vocabulary.MapPost("/{entryId:guid}/add", async (HttpContext context, Guid entryId, VocabularyAddInput input, ClaimsPrincipal user, IIdentityAccess identity, VocabularyUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(await useCases.AddAsync(await GetActor(user, identity, ct), entryId, input, ct));
});
vocabulary.MapGet("/due", async (HttpContext context, int? page, int? pageSize, ClaimsPrincipal user, IIdentityAccess identity, ReviewUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.DueAsync(await GetActor(user, identity, ct), page ?? 1, pageSize ?? 20, ct);
});
vocabulary.MapPost("/{id:guid}/review", async (HttpContext context, Guid id, ReviewInput input, ClaimsPrincipal user, IIdentityAccess identity, ReviewUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(await useCases.ReviewAsync(await GetActor(user, identity, ct), id, input, ct));
});
var vocabularyCollections = vocabulary.MapGroup("/collections");
vocabularyCollections.MapGet("", async (HttpContext context, string? level, string? topic, string? q, int? page,
    ClaimsPrincipal user, IIdentityAccess identity, VocabularyCollectionUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.ListAsync(await GetActor(user, identity, ct), level, topic, q, page ?? 1, ct);
});
vocabularyCollections.MapGet("/{slug}", async (HttpContext context, string slug, ClaimsPrincipal user,
    IIdentityAccess identity, VocabularyCollectionUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.DetailAsync(await GetActor(user, identity, ct), slug, ct);
});
vocabularyCollections.MapGet("/{slug}/groups/{groupId:guid}", async (HttpContext context, string slug, Guid groupId,
    int? page, ClaimsPrincipal user, IIdentityAccess identity, VocabularyCollectionUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.GroupAsync(await GetActor(user, identity, ct), slug, groupId, page ?? 1, ct);
});
var dictionary = api.MapGroup("/dictionary").RequireAuthorization();
dictionary.MapGet("", async (HttpContext context, string? q, int? limit, ClaimsPrincipal user, IIdentityAccess identity, DictionaryUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.SearchAsync(await GetActor(user, identity, ct), q, limit ?? 20, ct);
});
dictionary.MapGet("/{id:guid}", async (HttpContext context, Guid id, ClaimsPrincipal user, IIdentityAccess identity, DictionaryUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return await useCases.DetailAsync(await GetActor(user, identity, ct), id, ct);
});

var studio = api.MapGroup("/studio/courses").RequireAuthorization();
studio.AddEndpointFilter(async (context, next) =>
{
    context.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(context);
});
studio.MapGet("", async (ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) => await useCases.OwnAsync(await GetActor(user, identity, ct), ct));
studio.MapPost("", async (CreateCourse input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    Results.Ok(await useCases.CreateAsync(await GetActor(user, identity, ct), input.Title, input.Level, ct,
        input.Summary, input.Objective, input.Topics, academicDemo ? 0 : input.PriceVnd)));
studio.MapPost("/{id:guid}/scoring", async (Guid id, JsonElement input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
{
    var command = ScoringPolicyInput.ParseOverride(input);
    return await useCases.ConfigureScoringAsync(await GetActor(user, identity, ct), id, null, command.AccountId, command.Revision, command.Threshold, ct);
});
studio.MapPost("/{id:guid}/lessons/{lessonId:guid}/scoring", async (Guid id, Guid lessonId, JsonElement input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
{
    var command = ScoringPolicyInput.ParseOverride(input);
    return await useCases.ConfigureScoringAsync(await GetActor(user, identity, ct), id, lessonId, command.AccountId, command.Revision, command.Threshold, ct);
});
studio.MapPost("/{id:guid}/clone", async (Guid id, RevisionInput input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    Results.Json(await useCases.CloneAsync(await GetActor(user, identity, ct), id, input.Revision, ct), statusCode: StatusCodes.Status201Created));
studio.MapPost("/{id:guid}/archive", async (Guid id, RevisionInput input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.ArchiveAsync(await GetActor(user, identity, ct), id, input.Revision, ct));
studio.MapPost("/{id:guid}/lessons", async (Guid id, AddLesson input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.AddLessonAsync(await GetActor(user, identity, ct), id, input.Revision, input.Title, input.Instruction, ct, input.SectionId));
studio.MapPost("/{id:guid}/sections", async (Guid id, AddSection input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.AddSectionAsync(await GetActor(user, identity, ct), id, input.Revision, input.Title, input.Objective, ct));
studio.MapPost("/{id:guid}/sections/{sectionId:guid}/rename", async (Guid id, Guid sectionId, RenameSection input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.RenameSectionAsync(await GetActor(user, identity, ct), id, sectionId, input.Revision, input.Title, input.Objective, ct));
studio.MapPost("/{id:guid}/sections/reorder", async (Guid id, ReorderInput input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.ReorderSectionsAsync(await GetActor(user, identity, ct), id, input.Revision, input.Ids, ct));
studio.MapPost("/{id:guid}/sections/{sectionId:guid}/lessons/reorder", async (Guid id, Guid sectionId, ReorderInput input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.ReorderLessonsAsync(await GetActor(user, identity, ct), id, sectionId, input.Revision, input.Ids, ct));
studio.MapPost("/{id:guid}/lessons/{lessonId:guid}/edit", async (Guid id, Guid lessonId, EditLesson input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.EditLessonAsync(await GetActor(user, identity, ct), id, lessonId, input.Revision, input.Title, input.Instruction, ct));
studio.MapPost("/{id:guid}/lessons/{lessonId:guid}/move", async (Guid id, Guid lessonId, MoveLesson input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.MoveLessonAsync(await GetActor(user, identity, ct), id, lessonId, input.Revision, input.SectionId, input.Position, ct));
studio.MapPost("/{id:guid}/lessons/{lessonId:guid}/instruction-blocks", async (Guid id, Guid lessonId, AddInstructionBlock input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.AddInstructionBlockAsync(await GetActor(user, identity, ct), id, lessonId, input.Revision, input.Text, ct, input.RequiresAcknowledgment));
studio.MapPost("/{id:guid}/lessons/{lessonId:guid}/blocks/reorder", async (Guid id, Guid lessonId, ReorderInput input, ClaimsPrincipal user,
    IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.ReorderBlocksAsync(await GetActor(user, identity, ct), id, lessonId, input.Revision, input.Ids, ct));
studio.MapPost("/{id:guid}/lessons/{lessonId:guid}/exercises", async (Guid id, Guid lessonId, AddExercise input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.AddExerciseAsync(await GetActor(user, identity, ct), id, lessonId, input.Revision, input.Type,
        input.Prompt.GetRawText(), input.Answer.GetRawText(), input.Feedback, input.MaxPoints, input.Required, ct, input.Hint,
        normalizeTypingAnswer: academicDemo));
studio.MapGet("/{id:guid}/lessons/{lessonId:guid}/preview", async (HttpContext context, Guid id, Guid lessonId, Guid revision, ClaimsPrincipal user, IIdentityAccess identity, DraftPreviewUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(await useCases.GetAsync(await GetActor(user, identity, ct), id, lessonId, revision, ct));
});
studio.MapPost("/{id:guid}/lessons/{lessonId:guid}/preview/exercises/{exerciseId:guid}/submit", async (HttpContext context, Guid id, Guid lessonId, Guid exerciseId, DraftPreviewAnswer input, ClaimsPrincipal user, IIdentityAccess identity, DraftPreviewUseCases useCases, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(await useCases.SubmitAsync(await GetActor(user, identity, ct), id, lessonId, input.Revision, exerciseId, input.Answer, ct));
});
studio.MapPost("/{id:guid}/submit", async (Guid id, RevisionInput input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.SubmitAsync(await GetActor(user, identity, ct), id, input.Revision, ct, requireBankExercises: academicDemo));
api.MapGet("/admin/roles", async (int? page, HttpContext context, ClaimsPrincipal principal, IIdentityAccess identity, RoleInventoryUseCases useCases, IGovernedAdminRead read, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(await read.ExecuteAsync(Permissions.ManageRoles, false, async () => await useCases.ListAsync(await GetActor(principal, identity, ct), page ?? 1, ct), ct));
}).RequireAuthorization();
GovernanceEndpoints.Map(api);
TeacherProfileEndpoints.Map(api);
TeacherGuidanceEndpoints.Map(api, includeAssignments: !academicDemo);
CourseFeedbackEndpoints.Map(api);
TeacherCourseScopeEndpoints.Map(api);
TeacherAnalyticsEndpoints.Map(api);
AdminAnalyticsEndpoints.Map(api);
ScoringPolicyEndpoints.Map(api);
MediaEndpoints.Map(api);
var admin = api.MapGroup("/admin/courses").RequireAuthorization();
admin.MapGet("/published", async (int? page, string? q, HttpContext http, ClaimsPrincipal user, IIdentityAccess identity, CourseTakedownUseCases useCases, IGovernedAdminRead read, CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return await read.ExecuteAsync(Permissions.Unpublish, false, async () => await useCases.ListAsync(await GetActor(user, identity, ct), page ?? 1, q, ct), ct);
});
admin.MapPost("/{id:guid}/takedown", async (Guid id, TakedownInput input, HttpContext http, ClaimsPrincipal user, IIdentityAccess identity, CourseTakedownUseCases useCases, CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return await useCases.TakeDownAsync(await GetActor(user, identity, ct), id, input, ct);
});
admin.MapPost("/{id:guid}/restore", async (Guid id, RestorationInput input, HttpContext http, ClaimsPrincipal user,
    IIdentityAccess identity, CourseTakedownUseCases useCases, CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    await useCases.RestoreAsync(await GetActor(user, identity, ct), id, input, ct);
    return Results.NoContent();
});
admin.MapGet("/queue", async (string? status, int? page, int? pageSize, string? q, HttpContext http, ClaimsPrincipal user, IIdentityAccess identity, AdminReviewQueue queue, IGovernedAdminRead read, CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return await read.ExecuteAsync(Permissions.Review, false, async () => await queue.ListAsync(await GetActor(user, identity, ct), status, page ?? 1, pageSize ?? 20, ct, q), ct);
});
admin.MapGet("/{id:guid}/review-detail", async (Guid id, Guid revision, Guid? requestId, HttpContext http, ClaimsPrincipal user, IIdentityAccess identity, AdminReviewQueue queue, IGovernedAdminRead read, CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return await read.ExecuteAsync(Permissions.Review, false, async () => await queue.DetailAsync(await GetActor(user, identity, ct), id, revision, requestId, ct), ct);
});
admin.MapGet("", (ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, IGovernedAdminRead read, CancellationToken ct) => read.ExecuteAsync(Permissions.Review, false, async () => await useCases.PendingAsync(await GetActor(user, identity, ct), ct), ct));
admin.MapPost("/{id:guid}/approve", async (Guid id, ReviewDecisionInput input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.ApproveAsync(await GetActor(user, identity, ct), id, input.Revision, ct, input.ReviewRequestId));
admin.MapPost("/{id:guid}/review-assignment", async (Guid id, AcademicCourseReviewAssignments.Assignment input, ClaimsPrincipal user,
    IIdentityAccess identity, AcademicCourseReviewAssignments assignments, CancellationToken ct) =>
    Results.Ok(new
    {
        assignmentRevision = await assignments.AssignAsync(await GetActor(user, identity, ct), id, input, ct)
    }));
admin.MapPost("/{id:guid}/return", async (Guid id, ReturnInput input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.ReturnAsync(await GetActor(user, identity, ct), id, input.Revision, input.Note, ct, input.ReviewRequestId));
admin.MapPost("/{id:guid}/publish", async (Guid id, PublishInput input, ClaimsPrincipal user, IIdentityAccess identity, CourseUseCases useCases, CancellationToken ct) =>
    await useCases.PublishAsync(await GetActor(user, identity, ct), id, input.Revision, ct, input.ReviewRequestId, input.ExpectedActiveVersionId));
app.Run();

static bool ValidCredentials(Credentials c) => c.Email is { Length: > 0 and <= 254 } && new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(c.Email.Trim()) && c.Password is { Length: >= 8 and <= 128 };
static async Task<Actor> GetActor(ClaimsPrincipal principal, IIdentityAccess identity, CancellationToken ct)
{
    if (Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && await identity.GetActorAsync(id, ct) is { } actor)
        return actor;
    throw new UseCaseException(401, "identity.invalid_session", "Sign in again.");
}
record TeacherCredentials(string? Username, string? Password);
record Credentials(string Email, string Password, bool RememberMe = false);
record ForgotPasswordInput(string? Email);
record EnrollInput(Guid CourseVersionId, Guid? ExpectedAccountId = null);
record PathSelectionInput(Guid VersionId, Guid ExpectedAccountId, Guid? ExpectedSelectionId);
record StartSessionInput(Guid EnrollmentId, Guid LessonId, string Mode, string RequestKey, bool ForceNew);
record SubmitAnswerInput(Guid ExerciseId, Guid Revision, string RequestKey, JsonElement Answer);
record LearningCommandInput(Guid Revision, string RequestKey);
record ConfirmEmailInput(Guid UserId, string? Token);
record ResendConfirmationInput(string? Email);
record CreateCourse(string Title, string Level, string? Summary = null, string? Objective = null,
    IReadOnlyList<string>? Topics = null, int PriceVnd = 0);
record AddLesson(Guid Revision, string Title, string Instruction, Guid? SectionId = null);
record AddSection(Guid Revision, string Title, string? Objective = null);
record RenameSection(Guid Revision, string Title, string? Objective = null);
record EditLesson(Guid Revision, string Title, string Instruction);
record AddInstructionBlock(Guid Revision, string Text, bool RequiresAcknowledgment = false);
record AddExercise(Guid Revision, string Type, JsonElement Prompt, JsonElement Answer, string? Feedback = null,
    int? MaxPoints = null, bool? Required = null, string? Hint = null);
record ReorderInput(Guid Revision, IReadOnlyList<Guid> Ids);
record MoveLesson(Guid Revision, Guid SectionId, int? Position = null);
record DraftPreviewAnswer(Guid Revision, JsonElement Answer);
record RevisionInput(Guid Revision);
record ReviewDecisionInput(Guid Revision, Guid? ReviewRequestId = null);
record PublishInput(Guid Revision, Guid? ReviewRequestId = null, Guid? ExpectedActiveVersionId = null);
record ReturnInput(Guid Revision, string Note, Guid? ReviewRequestId = null);
public partial class Program { }
