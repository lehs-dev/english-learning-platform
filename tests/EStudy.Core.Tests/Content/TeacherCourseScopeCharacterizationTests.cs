using System.Text.Json;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Common;
using static EStudy.Core.Tests.Content.InMemoryTeacherCourseScopes;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Content;

internal static class TeacherCourseScopeCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Teacher-course scope characterization",
            (
                "Scope input validation runs synchronously before a transaction",
                InvalidInput
            ),
            (
                "Scope administration requires structural authority, assignment permission and all-teacher scope",
                AdministratorAuthority
            ),
            ("Scope writes require step-up while reads do not", StepUpBoundary),
            (
                "Changed account is rejected before looking up an assignment target",
                ChangedAccount
            ),
            (
                "Self, linked, missing and administrator targets are hidden",
                HiddenTargets
            ),
            (
                "Inactive teachers can lose scopes but cannot receive them",
                ActiveTeacherBoundary
            ),
            (
                "An absent anchor version remains a hidden assignment target",
                MissingVersion
            ),
            (
                "A course author cannot become an assigned teacher",
                AuthorOwnership
            ),
            (
                "Conflicting or incomplete contribution provenance hides the target",
                ConflictingProvenance
            ),
            (
                "Scope reads commit without publication lock or save",
                ReadProjection
            ),
            (
                "Scope writes lock governance before publication and load the scope afterwards",
                LockOrder
            ),
            (
                "A stale revision is rejected before recognizing identical scope flags",
                StaleReplay
            ),
            (
                "Identical scope flags commit without epoch, offering or audit mutations",
                UnchangedScope
            ),
            (
                "Scope creation preserves the anchor and exact audit JSON member names",
                CreateAndAudit
            ),
            (
                "Updating through a newer anchor keeps the original assignment anchor",
                OriginalAnchor
            ),
            (
                "Guidance revocation closes the offering before epoch advancement and scope audit",
                RevokeGuidance
            ),
            (
                "Absent or closed offerings produce no offering-revocation audit",
                ClosedOfferings
            ),
            (
                "Granting guidance again does not reopen an offering",
                RegrantGuidance
            ),
            (
                "Domain revision failures roll back before epoch or save",
                DomainFailure
            ),
            (
                "Concurrency and storage failures roll back scope, offering, epoch and audit",
                FailedSave
            ),
            (
                "Commit exceptions retain their original type outside domain-error translation",
                FailedCommit
            ),
            (
                "Guidance choices require a current trusted teacher session",
                GuidanceSession
            ),
            (
                "Authorized guidance choices preserve the projection and commit without save",
                GuidanceChoices
            )
        );

    private static Task InvalidInput() =>
        Sync(() =>
        {
            var context = new InMemoryTeacherCourseScopes();
            var valid = context.Change();
            TeacherCourseScopeInput[] invalid =
            [
                valid with
                {
                    ExpectedAccountId = Guid.Empty,
                },
                valid with
                {
                    TeacherId = Guid.Empty,
                },
                valid with
                {
                    AnchorVersionId = Guid.Empty,
                },
                valid with
                {
                    ExpectedRevision = Guid.Empty,
                },
                valid with
                {
                    Reason = null,
                },
                valid with
                {
                    Reason = "   ",
                },
                valid with
                {
                    Reason = new string('a', 501),
                },
                valid with
                {
                    Authoring = false,
                    Guidance = false,
                    Analytics = false,
                },
            ];
            foreach (var input in invalid)
                UseCaseError(400, "teachers.invalid_assignment", () =>
                {
                    _ = context.Service().ChangeAsync(input, default);
                });
            Equal(0, context.Events.Count);
        });

    private static async Task AdministratorAuthority()
    {
        Action<InMemoryTeacherCourseScopes>[] revoke =
        [
            context =>
                context.AdministratorGrants.Remove(Permissions.ManageRoles),
            context =>
                context.AdministratorGrants.Remove(Permissions.AssignTeachers),
            context => context.AdministratorScopes.Clear(),
        ];
        foreach (var change in revoke)
        {
            var context = new InMemoryTeacherCourseScopes();
            change(context);
            await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
                context.Service().ChangeAsync(context.Change(), default)
            );
            Equal(false, context.Events.Contains("target-version"));
            Equal(false, context.Events.Contains("publication-exclusive"));
            Equal(0, context.Commits);
        }
    }

    private static async Task StepUpBoundary()
    {
        var context = new InMemoryTeacherCourseScopes();
        context.Proof = context.Proof with { StepUpAt = null };
        Equal<TeacherCourseScopeView?>(
            null,
            await context.Service().ReadAsync(TeacherId, VersionId, default)
        );
        Equal(1, context.Commits);
        await UseCaseErrorAsync(403, "identity.step_up_required", () =>
            context.Service().ChangeAsync(context.Change(), default)
        );
        Equal(1, context.Commits);
        Equal(0, context.Saves);
    }

    private static async Task ChangedAccount()
    {
        var context = new InMemoryTeacherCourseScopes();
        await UseCaseErrorAsync(409, "identity.account_changed", () =>
            context
                .Service()
                .ChangeAsync(
                    context.Change() with
                    {
                        ExpectedAccountId = Guid.NewGuid(),
                    },
                    default
                )
        );
        Equal(false, context.Events.Contains("administrator-teacher-link"));
        Equal(false, context.Events.Contains("target-version"));
        Equal(0, context.Commits);
    }

    private static async Task HiddenTargets()
    {
        var self = new InMemoryTeacherCourseScopes();
        await UseCaseErrorAsync(404, "teachers.assignment_not_found", () =>
            self.Service()
                .ChangeAsync(
                    self.Change() with
                    {
                        TeacherId = AdministratorId,
                    },
                    default
                )
        );
        Equal(false, self.Events.Contains("administrator-teacher-link"));

        Action<InMemoryTeacherCourseScopes>[] makeHidden =
        [
            context => context.IsAdministratorsTeacher = true,
            context => context.HasTeacherLink = false,
            context => context.TeacherPermissions.Add(Permissions.AdminAccess),
        ];
        foreach (var change in makeHidden)
        {
            var context = new InMemoryTeacherCourseScopes();
            change(context);
            await UseCaseErrorAsync(404, "teachers.assignment_not_found", () =>
                context.Service().ChangeAsync(context.Change(), default)
            );
            Equal(false, context.Events.Contains("target-version"));
            Equal(0, context.Commits);
        }
    }

    private static async Task ActiveTeacherBoundary()
    {
        var context = new InMemoryTeacherCourseScopes { Eligible = false };
        context.AddExistingScope();
        await UseCaseErrorAsync(404, "teachers.assignment_not_found", () =>
            context
                .Service()
                .ChangeAsync(context.Change(analytics: true), default)
        );
        Equal(
            true,
            context.Events.Contains(
                "eligible:" + Permissions.ManageOwnTeacherProfile
            )
        );
        Equal(false, context.Events.Contains("target-version"));
        context.Events.Clear();
        var result = await context
            .Service()
            .ChangeAsync(context.Change(false, false, false), default);
        Equal(false, result.Authoring || result.Guidance || result.Analytics);
        Equal(
            false,
            context.Events.Any(item =>
                item.StartsWith("eligible:", StringComparison.Ordinal)
            )
        );
        Equal(1, context.Commits);
    }

    private static async Task MissingVersion()
    {
        var context = new InMemoryTeacherCourseScopes { Target = null };
        await UseCaseErrorAsync(404, "teachers.assignment_not_found", () =>
            context.Service().ChangeAsync(context.Change(), default)
        );
        Equal(false, context.Events.Contains("target-provenance"));
        Equal(false, context.Events.Contains("publication-exclusive"));
    }

    private static async Task AuthorOwnership()
    {
        var context = new InMemoryTeacherCourseScopes();
        context.Target = context.Target! with { AuthorId = TeacherId };
        await UseCaseErrorAsync(404, "teachers.assignment_not_found", () =>
            context.Service().ChangeAsync(context.Change(), default)
        );
        Equal(false, context.Events.Contains("target-provenance"));
        Equal(0, context.Commits);
    }

    private static async Task ConflictingProvenance()
    {
        var context = new InMemoryTeacherCourseScopes
        {
            ConflictingProvenance = true,
        };
        await UseCaseErrorAsync(404, "teachers.assignment_not_found", () =>
            context.Service().ReadAsync(TeacherId, VersionId, default)
        );
        Equal(false, context.Events.Contains("read-scope"));
        Equal(0, context.Commits);
    }

    private static async Task ReadProjection()
    {
        var context = new InMemoryTeacherCourseScopes { Eligible = false };
        context.AddExistingScope();
        var result = await context
            .Service()
            .ReadAsync(TeacherId, VersionId, default);
        Equal(context.Scope!.Revision, result!.Revision);
        Equal(1, context.Commits);
        Equal(0, context.Saves);
        Equal(false, context.Events.Contains("publication-exclusive"));
        Equal(false, context.Events.Contains("load-scope"));
        Equal(
            false,
            context.Events.Any(item =>
                item.StartsWith("eligible:", StringComparison.Ordinal)
            )
        );
    }

    private static async Task LockOrder()
    {
        var context = new InMemoryTeacherCourseScopes();
        await context.Service().ChangeAsync(context.Change(), default);
        Before(context, "begin-governance", "authority-transaction");
        Before(context, "administrator-proof", "target-version");
        Before(context, "target-provenance", "publication-exclusive");
        Before(context, "publication-exclusive", "load-scope");
        Before(context, "load-scope", "advance-epoch");
        Before(context, "advance-epoch", "save");
        Before(context, "save", "commit");
    }

    private static async Task StaleReplay()
    {
        var context = new InMemoryTeacherCourseScopes();
        context.AddExistingScope();
        await UseCaseErrorAsync(409, "teachers.assignment_conflict", () =>
            context
                .Service()
                .ChangeAsync(
                    context.Change() with
                    {
                        ExpectedRevision = Guid.NewGuid(),
                    },
                    default
                )
        );
        Equal(0, context.Saves);
        Equal(0, context.Commits);
        Equal(0, context.Audits.Count);
        Equal(7L, context.TeacherEpoch);
    }

    private static async Task UnchangedScope()
    {
        var context = new InMemoryTeacherCourseScopes();
        context.AddExistingScope();
        context.AddOffering();
        var originalRevision = context.Scope!.Revision;
        var result = await context
            .Service()
            .ChangeAsync(
                context.Change() with
                {
                    Reason = "different reason",
                },
                default
            );
        Equal(originalRevision, result.Revision);
        Equal(1, context.Commits);
        Equal(0, context.Saves);
        Equal(0, context.Audits.Count);
        Equal(7L, context.TeacherEpoch);
        Equal(false, context.Events.Contains("load-offering"));
    }

    private static async Task CreateAndAudit()
    {
        var context = new InMemoryTeacherCourseScopes();
        var result = await context
            .Service()
            .ChangeAsync(
                context.Change() with
                {
                    Reason = "  assigned by administrator  ",
                },
                default
            );
        Equal(TeacherId, result.TeacherId);
        Equal(CourseId, result.CourseId);
        Equal(VersionId, result.AnchorVersionId);
        Equal(Now, result.ChangedAt);
        Equal(8L, context.TeacherEpoch);
        var audit = context.Audits.Single();
        Equal("teachers.course_scope.change", audit.Action);
        Equal(AdministratorId, audit.ActorId);
        Equal("Course", audit.TargetType);
        Equal(CourseId, audit.TargetId);
        Equal(result.Revision, audit.CorrelationId);
        var details = JsonSerializer.SerializeToElement(audit.SafeDetails);
        Equal(
            "teacherId,previous,revision,Authoring,Guidance,Analytics,Reason",
            string.Join(
                ",",
                details.EnumerateObject().Select(property => property.Name)
            )
        );
        Equal(TeacherId, details.GetProperty("teacherId").GetGuid());
        Equal(JsonValueKind.Null, details.GetProperty("previous").ValueKind);
        Equal(result.Revision, details.GetProperty("revision").GetGuid());
        Equal(
            "assigned by administrator",
            details.GetProperty("Reason").GetString()
        );
        Equal(1, context.Commits);
    }

    private static async Task OriginalAnchor()
    {
        var context = new InMemoryTeacherCourseScopes();
        context.AddExistingScope();
        var originalRevision = context.Scope!.Revision;
        context.Target = context.Target! with { VersionId = Guid.NewGuid() };
        var result = await context
            .Service()
            .ChangeAsync(context.Change(analytics: true), default);
        Equal(VersionId, result.AnchorVersionId);
        Equal(false, originalRevision == result.Revision);
        Equal(true, result.Analytics);
        var previous = JsonSerializer
            .SerializeToElement(context.Audits.Single().SafeDetails)
            .GetProperty("previous");
        Equal(originalRevision, previous.GetProperty("Revision").GetGuid());
        Equal(VersionId, previous.GetProperty("AnchorVersionId").GetGuid());
    }

    private static async Task RevokeGuidance()
    {
        var context = new InMemoryTeacherCourseScopes();
        context.AddExistingScope();
        context.AddOffering();
        var oldRevision = context.Offering!.Revision;
        var offeringId = context.Offering.Id;
        await context
            .Service()
            .ChangeAsync(context.Change(guidance: false), default);
        Equal(false, context.Offering.IsOpen);
        Equal<int?>(5, context.Offering.Capacity);
        Equal(false, oldRevision == context.Offering.Revision);
        Equal(2, context.Audits.Count);
        var offeringAudit = context.Audits[0];
        Equal("teachers.offering.scope_revoke", offeringAudit.Action);
        Equal("TeacherOffering", offeringAudit.TargetType);
        Equal(offeringId, offeringAudit.TargetId);
        Equal(context.Offering.Revision, offeringAudit.CorrelationId);
        var details = JsonSerializer.SerializeToElement(
            offeringAudit.SafeDetails
        );
        Equal(
            "old,courseId",
            string.Join(
                ",",
                details.EnumerateObject().Select(property => property.Name)
            )
        );
        Equal(oldRevision, details.GetProperty("old").GetGuid());
        Equal(CourseId, details.GetProperty("courseId").GetGuid());
        Before(
            context,
            "load-offering",
            "audit:teachers.offering.scope_revoke"
        );
        Before(
            context,
            "audit:teachers.offering.scope_revoke",
            "advance-epoch"
        );
        Before(context, "advance-epoch", "audit:teachers.course_scope.change");
        Equal(1, context.Saves);
        Equal(1, context.Commits);
    }

    private static async Task ClosedOfferings()
    {
        foreach (var hasOffering in new[] { false, true })
        {
            var context = new InMemoryTeacherCourseScopes();
            context.AddExistingScope();
            if (hasOffering)
                context.AddOffering(false);
            var revision = context.Offering?.Revision;
            await context
                .Service()
                .ChangeAsync(context.Change(guidance: false), default);
            Equal(revision, context.Offering?.Revision);
            Equal(
                "teachers.course_scope.change",
                context.Audits.Single().Action
            );
            Equal(8L, context.TeacherEpoch);
        }
    }

    private static async Task RegrantGuidance()
    {
        var context = new InMemoryTeacherCourseScopes();
        context.AddExistingScope(guidance: false);
        context.AddOffering(false);
        var revision = context.Offering!.Revision;
        await context.Service().ChangeAsync(context.Change(), default);
        Equal(false, context.Offering.IsOpen);
        Equal(revision, context.Offering.Revision);
        Equal(false, context.Events.Contains("load-offering"));
        Equal("teachers.course_scope.change", context.Audits.Single().Action);
    }

    private static async Task DomainFailure()
    {
        var context = new InMemoryTeacherCourseScopes();
        context.AddExistingScope(changedAt: Now.AddMinutes(1));
        var revision = context.Scope!.Revision;
        await UseCaseErrorAsync(409, "teachers.assignment_conflict", () =>
            context
                .Service()
                .ChangeAsync(context.Change(analytics: true), default)
        );
        Equal(revision, context.Scope!.Revision);
        Equal(7L, context.TeacherEpoch);
        Equal(0, context.Saves);
        Equal(0, context.Commits);
        Equal(false, context.TransactionActive);
    }

    private static async Task FailedSave()
    {
        foreach (var concurrent in new[] { true, false })
        {
            var context = new InMemoryTeacherCourseScopes
            {
                SaveSucceeds = !concurrent,
            };
            if (!concurrent)
                context.SaveFailure = new IOException("storage unavailable");
            context.AddExistingScope();
            context.AddOffering();
            var scopeRevision = context.Scope!.Revision;
            var offeringRevision = context.Offering!.Revision;
            if (concurrent)
                await UseCaseErrorAsync(
                    409,
                    "teachers.assignment_conflict",
                    () =>
                        context
                            .Service()
                            .ChangeAsync(
                                context.Change(guidance: false),
                                default
                            )
                );
            else
                await ThrowsAsync<IOException>(() =>
                    context
                        .Service()
                        .ChangeAsync(context.Change(guidance: false), default)
                );
            Equal(scopeRevision, context.Scope!.Revision);
            Equal(true, context.Scope.Guidance);
            Equal(offeringRevision, context.Offering!.Revision);
            Equal(true, context.Offering.IsOpen);
            Equal(7L, context.TeacherEpoch);
            Equal(0, context.Audits.Count);
            Equal(1, context.Saves);
            Equal(0, context.Commits);
            Equal(false, context.TransactionActive);
        }
    }

    private static async Task FailedCommit()
    {
        var context = new InMemoryTeacherCourseScopes
        {
            CommitFailure = new DomainException(
                "commit.failure",
                "commit failed"
            ),
        };
        await ThrowsAsync<DomainException>(() =>
            context.Service().ChangeAsync(context.Change(), default)
        );
        Equal<TeacherCourseScopeView?>(
            null,
            await context.ReadAsync(TeacherId, CourseId, default)
        );
        Equal(0, context.Commits);
        Equal(0, context.Audits.Count);
        Equal(7L, context.TeacherEpoch);
    }

    private static async Task GuidanceSession()
    {
        Action<InMemoryTeacherCourseScopes>[] invalidate =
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
                        Permissions.AdminAccess,
                    },
                },
            context => context.CurrentStamp = false,
            context => context.Eligible = false,
        ];
        foreach (var change in invalidate)
        {
            var context = new InMemoryTeacherCourseScopes();
            change(context);
            await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
                context.Service().GuidanceCoursesAsync(default)
            );
            Equal(false, context.Events.Contains("guidance-courses"));
            Equal(0, context.Commits);
            Equal(0, context.Saves);
            Equal(false, context.TransactionActive);
        }
    }

    private static async Task GuidanceChoices()
    {
        var context = new InMemoryTeacherCourseScopes
        {
            Courses =
            [
                new(Guid.NewGuid(), "Alpha"),
                new(Guid.NewGuid(), "Beta"),
            ],
        };
        context.AdministratorGrants.Clear();
        var courses = await context.Service().GuidanceCoursesAsync(default);
        Equal(true, courses.SequenceEqual(context.Courses));
        Equal(
            "begin-governance,teacher-ticket,teacher-actor,teacher-stamp,eligible:"
                + Permissions.ManageOwnTeacherOffering
                + ",guidance-courses,commit,dispose",
            string.Join(",", context.Events)
        );
        Equal(1, context.Commits);
        Equal(0, context.Saves);
    }

    private static void Before(
        InMemoryTeacherCourseScopes context,
        string earlier,
        string later
    )
    {
        var earlierIndex = context.Events.IndexOf(earlier);
        var laterIndex = context.Events.IndexOf(later);
        Equal(true, earlierIndex >= 0 && laterIndex > earlierIndex);
    }
}
