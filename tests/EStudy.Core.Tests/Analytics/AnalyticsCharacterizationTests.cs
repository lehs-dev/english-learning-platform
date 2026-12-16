using System.Text.Json;
using EStudy.Application.Analytics;
using EStudy.Application.Analytics.Teaching;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using static EStudy.Core.Tests.Analytics.InMemoryAnalytics;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Analytics;

internal static class AnalyticsCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Analytics characterization",
            (
                "Teacher reports pin Vietnam dates and validate the requested lesson scope",
                () => Sync(ReportFilters)
            ),
            (
                "Analytics page and seal inputs fail synchronously before transaction work",
                InvalidInput
            ),
            (
                "Teacher analytics requires current ticket, exact analytics permission and teacher eligibility",
                TeacherAuthority
            ),
            (
                "Analytics pagination retains the fifty-row boundary and extra-row continuation flag",
                VersionPagination
            ),
            (
                "An unavailable scoped analytics version fails before publication locking",
                UnavailableRead
            ),
            (
                "Teacher analytics rechecks scope after acquiring a shared publication lock",
                SharedLockRecheck
            ),
            (
                "Analytics month validation runs after authority and publication recheck",
                ClosedMonth
            ),
            (
                "Reading an unsealed cohort returns null rates without calculating or writing",
                UnsealedRead
            ),
            (
                "Reading a sealed cohort uses the stored rates without recounting",
                SealedRead
            ),
            (
                "Sealing requires structural authority, both global scopes and recent step-up",
                SealAuthority
            ),
            (
                "A changed sealing account fails before the published-version lookup",
                ChangedSealingAccount
            ),
            (
                "Sealing rechecks publication under an exclusive lock",
                ExclusiveLockRecheck
            ),
            (
                "Replaying an existing seal commits without recounting, audit or save",
                ReplaySeal
            ),
            (
                "A new seal applies cohort thresholds and preserves exact audit JSON",
                SealMetricsAndAudit
            ),
            (
                "A suppressed seal remains suppressed when later cohorts grow",
                SuppressedSeal
            ),
            (
                "A failed seal save rolls back its release and audit",
                FailedSealSave
            ),
            (
                "Administrator analytics requires all-learner scope but neither structural authority nor step-up",
                AdministratorAuthority
            ),
            (
                "Administrator window validation follows authority and precedes queries",
                AdministratorWindow
            ),
            (
                "Administrator analytics preserves projection totals and commits without saving",
                AdministratorProjection
            ),
            (
                "Administrator query failures roll back the read transaction",
                FailedAdministratorQuery
            )
        );

    private static void ReportFilters()
    {
        var now = new DateTimeOffset(2026, 12, 12, 17, 0, 0, TimeSpan.Zero);
        var today = new DateOnly(2026, 12, 13);
        var filter = TeacherReportFilter.Create(
            null,
            null,
            null,
            null,
            null,
            now
        );
        Equal(today, filter.Last);
        Equal(today.AddDays(-29), filter.First);
        Equal(now.AddDays(-29), filter.Beginning);
        Equal(now.AddDays(1), filter.Until);
        var first = today.AddDays(-365);
        Equal(
            first,
            TeacherReportFilter
                .Create(first, today, null, null, "Published", now)
                .First
        );
        UseCaseError(400, "academic.invalid", () =>
            TeacherReportFilter.Create(
                first.AddDays(-1),
                today,
                null,
                null,
                null,
                now
            )
        );
        UseCaseError(400, "academic.invalid", () =>
            TeacherReportFilter.Create(null, null, null, null, "1", now)
        );
        var course = new ReportCourse(Guid.NewGuid(), "Course", 1, "Published");
        var lesson = new ReportLesson(Guid.NewGuid(), "Lesson", course.Id);
        var scoped = filter with { LessonId = lesson.Id };
        Equal<Guid?>(course.Id, scoped.ResolveVersion([course], [lesson]));
        UseCaseError(404, "academic.not_found", () =>
            scoped.ResolveVersion([course], [])
        );
        var other = course with { Id = Guid.NewGuid() };
        UseCaseError(404, "academic.not_found", () =>
            (scoped with { CourseVersionId = other.Id }).ResolveVersion(
                [course, other],
                [lesson]
            )
        );
    }

    private static Task InvalidInput() =>
        Sync(() =>
        {
            var context = new InMemoryAnalytics();
            var service = context.Teacher();
            foreach (var page in new[] { 0, 10001 })
                UseCaseError(400, "analytics.invalid_page", () =>
                {
                    _ = service.VersionsAsync(page, default);
                });
            var input = context.SealInput();
            SealAnalyticsInput[] invalid =
            [
                input with
                {
                    ExpectedAccountId = Guid.Empty,
                },
                input with
                {
                    CourseVersionId = Guid.Empty,
                },
                input with
                {
                    Reason = null,
                },
                input with
                {
                    Reason = "  ",
                },
                input with
                {
                    Reason = new string('x', 501),
                },
            ];
            foreach (var value in invalid)
                UseCaseError(400, "analytics.invalid_seal", () =>
                {
                    _ = service.SealAsync(value, default);
                });
            Equal(0, context.Events.Count);
        });

    private static async Task TeacherAuthority()
    {
        Action<InMemoryAnalytics>[] invalidate =
        [
            context => context.Session = null,
            context =>
                context.Session = context.Session! with { ExpiresAt = Now },
            context => context.TeacherActor = null,
            context =>
                context.TeacherActor = context.TeacherActor! with
                {
                    AccountKind = "Learner",
                },
            context =>
                context.TeacherActor = context.TeacherActor! with
                {
                    Permissions = new HashSet<string>
                    {
                        Permissions.ReadTeacherAnalytics,
                        Permissions.AdminAccess,
                    },
                },
            context =>
                context.TeacherActor = context.TeacherActor! with
                {
                    Permissions = new HashSet<string>(),
                },
            context => context.CurrentStamp = false,
            context => context.EligibleTeacher = false,
        ];
        foreach (var change in invalidate)
        {
            var context = new InMemoryAnalytics();
            change(context);
            await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
                context.Teacher().VersionsAsync(1, default)
            );
            Equal(false, context.Events.Contains("versions"));
            Equal(0, context.Commits);
            Equal(false, context.TransactionActive);
        }
    }

    private static async Task VersionPagination()
    {
        var context = new InMemoryAnalytics
        {
            Versions = Enumerable
                .Range(1, 101)
                .Select(number => new TeacherAnalyticsVersion(
                    Guid.NewGuid(),
                    "Course",
                    number
                ))
                .ToList(),
        };
        var second = await context.Teacher().VersionsAsync(2, default);
        Equal(50, context.Offset);
        Equal(51, context.Limit);
        Equal(2, second.Page);
        Equal(50, second.Items.Count);
        Equal(51, second.Items[0].Number);
        Equal(100, second.Items[^1].Number);
        Equal(true, second.HasMore);
        var third = await context.Teacher().VersionsAsync(3, default);
        Equal(1, third.Items.Count);
        Equal(false, third.HasMore);
        Equal(2, context.Commits);
        Equal(0, context.Saves);
    }

    private static async Task UnavailableRead()
    {
        var context = new InMemoryAnalytics { ScopedCourse = null };
        await UseCaseErrorAsync(404, "analytics.version_unavailable", () =>
            context.Teacher().ReadAsync(VersionId, 2026, 11, default)
        );
        Equal(
            false,
            context.Events.Any(item =>
                item.StartsWith("publication:", StringComparison.Ordinal)
            )
        );
        Equal(false, context.Events.Contains("read-seal"));
        Equal(0, context.Commits);
    }

    private static async Task SharedLockRecheck()
    {
        var context = new InMemoryAnalytics { ScopedAfterLock = false };
        await UseCaseErrorAsync(404, "analytics.version_unavailable", () =>
            context.Teacher().ReadAsync(VersionId, 2026, 11, default)
        );
        Before(context, "begin-governance", "teacher-ticket");
        Before(context, "scoped-course", "publication:Shared");
        Before(context, "publication:Shared", "recheck-scoped");
        Equal(false, context.Events.Contains("read-seal"));
        Equal(0, context.Commits);
    }

    private static async Task ClosedMonth()
    {
        var context = new InMemoryAnalytics();
        await UseCaseErrorAsync(400, "analytics.invalid_month", () =>
            context.Teacher().ReadAsync(VersionId, 2026, 12, default)
        );
        Equal(true, context.Events.Contains("recheck-scoped"));
        Equal(false, context.Events.Contains("read-seal"));
        Equal(0, context.Commits);
    }

    private static async Task UnsealedRead()
    {
        var context = new InMemoryAnalytics();
        var result = await context
            .Teacher()
            .ReadAsync(VersionId, 2026, 11, default);
        Equal(VersionId, result.CourseVersionId);
        Equal(
            new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero),
            result.PeriodStartUtc
        );
        Equal(
            new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
            result.PeriodEndUtc
        );
        Equal<decimal?>(null, result.CompletionRatePercent);
        Equal<decimal?>(null, result.ErrorRatePercent);
        Equal(false, context.Events.Contains("cohort-counts"));
        Equal(false, context.Events.Contains("add-seal"));
        Equal(0, context.Saves);
        Equal(0, context.Audits.Count);
        Equal(1, context.Commits);
    }

    private static async Task SealedRead()
    {
        var context = new InMemoryAnalytics { Counts = new(0, 0, 0, 0, 0, 0) };
        context.AddExistingSeal(25m, 10m);
        var result = await context
            .Teacher()
            .ReadAsync(VersionId, 2026, 11, default);
        Equal<decimal?>(25m, result.CompletionRatePercent);
        Equal<decimal?>(10m, result.ErrorRatePercent);
        Equal(false, context.Events.Contains("cohort-counts"));
        Equal(1, context.Commits);
    }

    private static async Task SealAuthority()
    {
        Action<InMemoryAnalytics>[] revoke =
        [
            context =>
                context.AdministratorGrants.Remove(Permissions.ManageRoles),
            context =>
                context.AdministratorGrants.Remove(
                    Permissions.ReadTeacherAnalytics
                ),
            context =>
                context.AdministratorScopes.Remove(
                    UserManagementScope.AllLearners
                ),
            context =>
                context.AdministratorScopes.Remove(
                    UserManagementScope.AllTeachers
                ),
        ];
        foreach (var change in revoke)
        {
            var context = new InMemoryAnalytics();
            change(context);
            await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
                context.Teacher().SealAsync(context.SealInput(), default)
            );
            Equal(false, context.Events.Contains("published-course"));
            Equal(0, context.Commits);
        }
        var expired = new InMemoryAnalytics();
        expired.Proof = expired.Proof with { StepUpAt = Now.AddMinutes(-5) };
        await UseCaseErrorAsync(403, "identity.step_up_required", () =>
            expired.Teacher().SealAsync(expired.SealInput(), default)
        );
        Equal(false, expired.Events.Contains("published-course"));
    }

    private static async Task ChangedSealingAccount()
    {
        var context = new InMemoryAnalytics();
        await UseCaseErrorAsync(409, "identity.account_changed", () =>
            context
                .Teacher()
                .SealAsync(
                    context.SealInput() with
                    {
                        ExpectedAccountId = Guid.NewGuid(),
                    },
                    default
                )
        );
        Equal(false, context.Events.Contains("published-course"));
        Equal(0, context.Commits);
    }

    private static async Task ExclusiveLockRecheck()
    {
        var context = new InMemoryAnalytics { PublishedAfterLock = false };
        await UseCaseErrorAsync(404, "analytics.version_unavailable", () =>
            context.Teacher().SealAsync(context.SealInput(), default)
        );
        Before(context, "begin-governance", "administrator-proof");
        Before(context, "published-course", "publication:Exclusive");
        Before(context, "publication:Exclusive", "recheck-published");
        Equal(false, context.Events.Contains("read-seal"));
        Equal(false, context.Events.Contains("cohort-counts"));
        Equal(0, context.Commits);
    }

    private static async Task ReplaySeal()
    {
        var context = new InMemoryAnalytics();
        context.AddExistingSeal();
        var previous = context.Seal;
        var result = await context
            .Teacher()
            .SealAsync(
                context.SealInput() with
                {
                    Reason = "another reason",
                },
                default
            );
        Equal(previous, context.Seal);
        Equal(previous!.CompletionRatePercent, result.CompletionRatePercent);
        Equal(false, context.Events.Contains("cohort-counts"));
        Equal(0, context.Audits.Count);
        Equal(0, context.Saves);
        Equal(1, context.Commits);
    }

    private static async Task SealMetricsAndAudit()
    {
        var context = new InMemoryAnalytics();
        var result = await context
            .Teacher()
            .SealAsync(
                context.SealInput() with
                {
                    Reason = "  release cohort  ",
                },
                default
            );
        Equal<decimal?>(66.67m, result.CompletionRatePercent);
        Equal<decimal?>(26.67m, result.ErrorRatePercent);
        Equal(AdministratorId, context.Seal!.SealedBy);
        Equal(Now, context.Seal.SealedAt);
        var audit = context.Audits.Single();
        Equal("analytics.teacher.seal", audit.Action);
        Equal("CourseVersion", audit.TargetType);
        Equal(VersionId, audit.TargetId);
        Equal(AdministratorId, audit.ActorId);
        Equal(Now, audit.OccurredAt);
        Equal(false, audit.CorrelationId == Guid.Empty);
        var details = JsonSerializer.SerializeToElement(audit.SafeDetails);
        Equal(
            "PeriodStartUtc,Reason",
            string.Join(
                ",",
                details.EnumerateObject().Select(property => property.Name)
            )
        );
        Equal(
            result.PeriodStartUtc,
            details.GetProperty("PeriodStartUtc").GetDateTimeOffset()
        );
        Equal("release cohort", details.GetProperty("Reason").GetString());
        Before(context, "read-seal", "cohort-counts");
        Before(context, "cohort-counts", "add-seal");
        Before(context, "add-seal", "audit");
        Before(context, "audit", "save");
        Before(context, "save", "commit");
        Equal(1, context.Saves);
        Equal(1, context.Commits);
    }

    private static async Task SuppressedSeal()
    {
        var context = new InMemoryAnalytics
        {
            Counts = new(12, 8, 6, 15, 4, 4),
        };
        var first = await context
            .Teacher()
            .SealAsync(context.SealInput(), default);
        Equal<decimal?>(null, first.CompletionRatePercent);
        Equal<decimal?>(null, first.ErrorRatePercent);
        Equal(true, context.Seal is not null);
        context.Counts = new(20, 15, 10, 30, 5, 10);
        var second = await context
            .Teacher()
            .SealAsync(context.SealInput(), default);
        Equal(first, second);
        Equal(1, context.Events.Count(item => item == "cohort-counts"));
        Equal(1, context.Audits.Count);
        Equal(1, context.Saves);
        Equal(2, context.Commits);
    }

    private static async Task FailedSealSave()
    {
        var context = new InMemoryAnalytics
        {
            SaveFailure = new IOException("storage unavailable"),
        };
        await ThrowsAsync<IOException>(() =>
            context.Teacher().SealAsync(context.SealInput(), default)
        );
        Equal(true, context.Seal is null);
        Equal(0, context.Audits.Count);
        Equal(1, context.Saves);
        Equal(0, context.Commits);
        Equal(false, context.TransactionActive);
    }

    private static async Task AdministratorAuthority()
    {
        var context = new InMemoryAnalytics();
        context.AdministratorGrants.Clear();
        context.AdministratorGrants.UnionWith([
            Permissions.AdminAccess,
            Permissions.ReadAnalytics,
        ]);
        context.AdministratorScopes.Remove(UserManagementScope.AllTeachers);
        context.Proof = context.Proof with { StepUpAt = null };
        await context.Administrator().ReadAsync(null, null, null, default);
        Equal(1, context.Commits);
        context.AdministratorScopes.Clear();
        context.Events.Clear();
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            context.Administrator().ReadAsync(null, null, null, default)
        );
        Equal(false, context.Events.Contains("administrator-counts"));
        Equal(1, context.Commits);
    }

    private static async Task AdministratorWindow()
    {
        var context = new InMemoryAnalytics();
        await UseCaseErrorAsync(400, "analytics.invalid_window", () =>
            context.Administrator().ReadAsync("90", null, null, default)
        );
        Equal(true, context.Events.Contains("administrator-proof"));
        Equal(false, context.Events.Contains("administrator-counts"));
        Equal(0, context.Commits);
        context.AdministratorGrants.Remove(Permissions.ReadAnalytics);
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            context.Administrator().ReadAsync("90", null, null, default)
        );
        Equal(false, context.Events.Contains("administrator-counts"));
    }

    private static async Task AdministratorProjection()
    {
        var context = new InMemoryAnalytics();
        var result = await context
            .Administrator()
            .ReadAsync(null, null, null, default);
        Equal(Now.AddDays(-7), result.FromUtc);
        Equal(Now, result.ToUtc);
        Equal(7L, result.NewEnrollments);
        Equal(11L, result.SessionStarts);
        var custom = await context
            .Administrator()
            .ReadAsync(
                null,
                "2026-10-01T00:00:00Z",
                "2026-11-01T00:00:00+00:00",
                default
            );
        Equal(
            new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero),
            custom.FromUtc
        );
        Equal(
            new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero),
            custom.ToUtc
        );
        Equal(2, context.Commits);
        Equal(0, context.Saves);
        Equal(
            false,
            context.Events.Any(item =>
                item.StartsWith("publication:", StringComparison.Ordinal)
            )
        );
    }

    private static async Task FailedAdministratorQuery()
    {
        var context = new InMemoryAnalytics
        {
            QueryFailure = new IOException("query unavailable"),
        };
        await ThrowsAsync<IOException>(() =>
            context.Administrator().ReadAsync(null, null, null, default)
        );
        Equal(0, context.Commits);
        Equal(0, context.Saves);
        Equal(false, context.TransactionActive);
    }

    private static void Before(
        InMemoryAnalytics context,
        string earlier,
        string later
    )
    {
        var earlierIndex = context.Events.IndexOf(earlier);
        Equal(
            true,
            earlierIndex >= 0 && context.Events.IndexOf(later) > earlierIndex
        );
    }
}
