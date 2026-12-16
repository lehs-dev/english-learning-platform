using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;
using static EStudy.Core.Tests.Content.InMemoryCourseAuthoring;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Content;

internal static class CourseAuthoringCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Course-authoring characterization",
            ("Disabling tuition removes both prices and paid filters", () =>
                Sync(Tuition)
            ),
            (
                "Draft mutation authorizes and records the refreshed actor",
                RefreshedAuthor
            ),
            (
                "Revoked authoring permission is rejected before repository access",
                RevokedPermission
            ),
            ("A stale draft revision prevents mutation and save", StaleDraft),
            (
                "Structure and block reorders use the dedicated reorder commit",
                ReorderCommit
            ),
            (
                "Shared draft mutation preserves missing, invalid-order and non-editable error mappings",
                MutationErrors
            ),
            (
                "Submission validates ready media before the teacher question-bank gate",
                SubmissionBoundary
            ),
            (
                "Scoring checks current teacher identity and explicit scoring permission before loading",
                ScoringAuthority
            ),
            (
                "Teacher exercise creation retains the question-bank requirement",
                TeacherExercise
            ),
            (
                "Linked reviewers are rejected before media validation or decision audit",
                ReviewIndependence
            ),
            (
                "Approval and return preserve review rounds, audits and media-validation differences",
                EditorialDecisions
            ),
            (
                "An earlier approval cannot authorize a reopened version",
                ReviewRoundIsolation
            ),
            (
                "Historical contributors cannot approve or publish a version",
                ContributorIndependence
            ),
            (
                "Publication operations enter the security boundary before checking current permissions",
                PublicationAuthority
            ),
            (
                "Cloning acquires the exclusive course lock before reading and preserves lineage",
                CloneVersion
            ),
            (
                "Publication supersession flushes the old window before inserting its replacement",
                PublishSupersession
            ),
            (
                "Archiving requires the original owner and closes the active publication",
                ArchiveVersion
            ),
            (
                "A failed draft save does not commit the outer security transaction",
                FailedSave
            )
        );

    private static void Tuition()
    {
        var demo = new CourseTuitionPolicy(false);
        var standard = new CourseTuitionPolicy(true);
        Equal(0, demo.Price(50000));
        Equal(50000, standard.Price(50000));
        foreach (var paid in new bool?[] { true, false, null })
        {
            Equal<bool?>(null, demo.PaidFilter(paid));
            Equal(paid, standard.PaidFilter(paid));
        }
    }

    private static async Task RefreshedAuthor()
    {
        var context = new InMemoryCourseAuthoring();
        var collaboratorId = Guid.NewGuid();
        context.CurrentActor = Author with { Id = collaboratorId };
        var result = await context
            .Drafts()
            .AddSectionAsync(
                Author,
                context.Course.Id,
                context.Course.Revision,
                "Second section",
                null,
                default
            );
        Equal<Guid?>(collaboratorId, context.LastAuthorChecked);
        Equal(
            true,
            context.Course.Contributors.Any(contributor =>
                contributor.UserId == collaboratorId
            )
        );
        Equal(2, result.Sections!.Count);
        Equal(1, context.Saves);
        Before(context, "security:" + Permissions.Create, "find-course");
        Before(context, "author-access", "save");
        Before(context, "save", "security-commit");
    }

    private static async Task RevokedPermission()
    {
        var context = new InMemoryCourseAuthoring
        {
            CurrentActor = Author with { Permissions = new HashSet<string>() },
        };
        await UseCaseErrorAsync(403, "access.denied", () =>
            context
                .Drafts()
                .AddSectionAsync(
                    Author,
                    context.Course.Id,
                    context.Course.Revision,
                    "Section",
                    null,
                    default
                )
        );
        Equal(false, context.Events.Contains("find-course"));
        Equal(false, context.Events.Contains("security-commit"));
        Equal(0, context.Saves);
    }

    private static async Task StaleDraft()
    {
        var context = new InMemoryCourseAuthoring();
        await UseCaseErrorAsync(409, "content.stale_revision", () =>
            context
                .Drafts()
                .AddSectionAsync(
                    Author,
                    context.Course.Id,
                    Guid.NewGuid(),
                    "Section",
                    null,
                    default
                )
        );
        Equal(1, context.Course.Sections.Count);
        Equal(0, context.Saves);
        Equal(false, context.Events.Contains("security-commit"));
    }

    private static async Task ReorderCommit()
    {
        var context = new InMemoryCourseAuthoring();
        context.Course.AddSection(
            Guid.NewGuid(),
            "Second section",
            null,
            Guid.NewGuid()
        );
        var sectionIds = context
            .Course.Sections.Reverse()
            .Select(section => section.Id)
            .ToArray();
        await context
            .Drafts()
            .ReorderSectionsAsync(
                Author,
                context.Course.Id,
                context.Course.Revision,
                sectionIds,
                default
            );
        Equal(sectionIds[0], context.Course.Sections[0].Id);
        var lesson = context.Course.Lessons.Single();
        context.Course.AddInstructionBlock(
            lesson.Id,
            "Another instruction",
            Guid.NewGuid(),
            Guid.NewGuid()
        );
        var blockIds = lesson
            .Blocks.Reverse()
            .Select(block => block.Id)
            .ToArray();
        await context
            .Content()
            .ReorderBlocksAsync(
                Author,
                context.Course.Id,
                lesson.Id,
                context.Course.Revision,
                blockIds,
                default
            );
        Equal(
            1,
            lesson.Blocks.Single(block => block.Id == blockIds[0]).Position
        );
        Equal(2, context.ReorderSaves);
        Equal(0, context.Saves);
    }

    private static async Task MutationErrors()
    {
        var context = new InMemoryCourseAuthoring();
        await UseCaseErrorAsync(404, "content.not_found", () =>
            context
                .Drafts()
                .EditLessonAsync(
                    Author,
                    context.Course.Id,
                    Guid.NewGuid(),
                    context.Course.Revision,
                    "Title",
                    "Instruction",
                    default
                )
        );
        await UseCaseErrorAsync(400, "content.invalid_order", () =>
            context
                .Drafts()
                .ReorderSectionsAsync(
                    Author,
                    context.Course.Id,
                    context.Course.Revision,
                    [],
                    default
                )
        );
        context.PrepareReview();
        await UseCaseErrorAsync(409, "content.not_editable", () =>
            context
                .Drafts()
                .AddSectionAsync(
                    Author,
                    context.Course.Id,
                    context.Course.Revision,
                    "Title",
                    null,
                    default
                )
        );
        Equal(0, context.Saves);
        Equal(0, context.ReorderSaves);
    }

    private static async Task SubmissionBoundary()
    {
        var context = new InMemoryCourseAuthoring();
        var lesson = context.Course.Lessons.Single();
        context.Course.AddExercise(
            lesson.Id,
            ExerciseType.Typing,
            "{\"prompt\":\"Type hello\"}",
            "{\"expected\":\"hello\"}",
            null,
            1,
            true,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid()
        );
        await UseCaseErrorAsync(400, "content.use_question_bank", () =>
            context
                .Submission()
                .SubmitAsync(
                    Author,
                    context.Course.Id,
                    context.Course.Revision,
                    default,
                    requireBankExercises: true
                )
        );
        Equal(true, context.Events.Contains("ready-media:Draft"));
        Equal(PublicationStatus.Draft, context.Course.Status);
        Equal(0, context.Saves);
        var result = await context
            .Submission()
            .SubmitAsync(
                Author,
                context.Course.Id,
                context.Course.Revision,
                default
            );
        Equal("InReview", result.Status);
        Equal(AuthorId, context.Course.ReviewRequests.Single().SubmittedBy);
        Equal(1, context.Saves);
    }

    private static async Task ScoringAuthority()
    {
        Action<InMemoryCourseAuthoring>[] invalidate =
        [
            context =>
                context.CurrentActor = Author with { Id = Guid.NewGuid() },
            context =>
                context.CurrentActor = Author with { AccountKind = "Admin" },
            context =>
                context.CurrentActor = Author with
                {
                    Permissions = new HashSet<string> { Permissions.Create },
                },
        ];
        foreach (var change in invalidate)
        {
            var invalid = new InMemoryCourseAuthoring();
            change(invalid);
            await UseCaseErrorAsync(403, "access.denied", () =>
                invalid
                    .Scoring()
                    .ConfigureScoringAsync(
                        Author,
                        invalid.Course.Id,
                        null,
                        AuthorId,
                        invalid.Course.Revision,
                        75m,
                        default
                    )
            );
            Equal(false, invalid.Events.Contains("find-course"));
            Equal(0, invalid.Saves);
        }
        var context = new InMemoryCourseAuthoring();
        var result = await context
            .Scoring()
            .ConfigureScoringAsync(
                Author,
                context.Course.Id,
                null,
                AuthorId,
                context.Course.Revision,
                75m,
                default
            );
        Equal<decimal?>(75m, result.PassThresholdOverride);
        Equal(1, context.Saves);
    }

    private static async Task TeacherExercise()
    {
        var context = new InMemoryCourseAuthoring();
        await UseCaseErrorAsync(400, "content.use_question_bank", () =>
            context
                .Content()
                .AddExerciseAsync(
                    Author,
                    context.Course.Id,
                    context.Course.Lessons.Single().Id,
                    context.Course.Revision,
                    "typing",
                    "{\"prompt\":\"Type hello\"}",
                    "{\"expected\":\"hello\"}",
                    null,
                    null,
                    null,
                    default
                )
        );
        Equal(1, context.Course.Lessons.Single().Blocks.Count);
        Equal(0, context.Saves);
    }

    private static async Task ReviewIndependence()
    {
        var context = new InMemoryCourseAuthoring { CurrentActor = Reviewer };
        context.PrepareReview();
        context.LinkedAccounts.Add(ReviewerId, AuthorId);
        await UseCaseErrorAsync(409, "content.self_review", () =>
            context
                .Decisions()
                .ApproveAsync(
                    Reviewer,
                    context.Course.Id,
                    context.Course.Revision,
                    default,
                    context.Course.OpenReviewRequestId
                )
        );
        Equal(
            false,
            context.Events.Any(item =>
                item.StartsWith("ready-media:", StringComparison.Ordinal)
            )
        );
        Equal(0, context.Audits.Count);
        Equal(0, context.Saves);
    }

    private static async Task EditorialDecisions()
    {
        var approval = new InMemoryCourseAuthoring { CurrentActor = Reviewer };
        approval.PrepareReview();
        var oldRevision = approval.Course.Revision;
        var round = approval.Course.OpenReviewRequestId;
        var approved = await approval
            .Decisions()
            .ApproveAsync(
                Reviewer,
                approval.Course.Id,
                oldRevision,
                default,
                round
            );
        Equal("Approved", approved.Status);
        Equal(round, approval.Audits.Single().ReviewRequestId);
        Equal(oldRevision, approval.Audits.Single().ExpectedRevision);
        Equal(approved.Revision, approval.Audits.Single().Revision);
        Before(approval, "ready-media:InReview", "audit:Approve");
        Before(approval, "audit:Approve", "save");
        var returned = new InMemoryCourseAuthoring { CurrentActor = Reviewer };
        returned.PrepareReview();
        var result = await returned
            .Decisions()
            .ReturnAsync(
                Reviewer,
                returned.Course.Id,
                returned.Course.Revision,
                "  Please improve the lesson.  ",
                default,
                returned.Course.OpenReviewRequestId
            );
        Equal("ChangesRequested", result.Status);
        Equal("Please improve the lesson.", result.ReviewNote);
        Equal(EditorialReviewAction.Return, returned.Audits.Single().Action);
        Equal(
            false,
            returned.Events.Any(item =>
                item.StartsWith("ready-media:", StringComparison.Ordinal)
            )
        );
        Equal(1, returned.Saves);
    }

    private static async Task ReviewRoundIsolation()
    {
        var context = new InMemoryCourseAuthoring { CurrentActor = Reviewer };
        context.PrepareReview();
        var version = context.Course;
        var former = version.ReviewRequests.Single();
        version.Approve(ReviewerId, Guid.NewGuid(), Now.AddDays(-2), former.Id);
        Equal<Guid?>(former.Id, version.ApprovedReviewRequestId);
        version.ReopenApprovedForEditing(AuthorId, Guid.NewGuid());
        Equal<Guid?>(null, version.ApprovedReviewRequestId);

        var next = Guid.NewGuid();
        var revision = Guid.NewGuid();
        version.SubmitForReview(revision, next, Now.AddDays(-1));
        Equal<Guid?>(next, version.OpenReviewRequestId);
        Equal(
            2,
            version.ReviewRequests.Single(request => request.Id == next).Round
        );
        await UseCaseErrorAsync(409, "content.review_request_mismatch", () =>
            context
                .Decisions()
                .ApproveAsync(
                    Reviewer,
                    version.Id,
                    revision,
                    default,
                    former.Id
                )
        );
        Equal(revision, version.Revision);
        Equal<Guid?>(next, version.OpenReviewRequestId);
        Equal(EditorialReviewStatus.Approved, former.Status);

        var approval = Guid.NewGuid();
        version.Approve(ReviewerId, approval, Now, next);
        context.CurrentActor = Publisher;
        await UseCaseErrorAsync(409, "content.review_request_mismatch", () =>
            context
                .Publications()
                .PublishAsync(
                    Publisher,
                    version.Id,
                    approval,
                    default,
                    former.Id
                )
        );
        Equal(approval, version.Revision);
        Equal<Guid?>(next, version.ApprovedReviewRequestId);
        Equal<Guid?>(null, version.OpenReviewRequestId);
        Equal(0, context.Audits.Count);
        Equal(0, context.Saves);
    }

    private static async Task ContributorIndependence()
    {
        var context = new InMemoryCourseAuthoring { CurrentActor = Reviewer };
        var version = context.Course;
        version.RecordContribution(ReviewerId);
        version.RecordContribution(PublisherId);
        context.PrepareReview();
        var round = version.OpenReviewRequestId;
        await UseCaseErrorAsync(409, "content.self_review", () =>
            context
                .Decisions()
                .ApproveAsync(
                    Reviewer,
                    version.Id,
                    version.Revision,
                    default,
                    round
                )
        );
        Equal(round, version.OpenReviewRequestId);

        version.Approve(Guid.NewGuid(), Guid.NewGuid(), Now, round);
        context.CurrentActor = Publisher;
        await UseCaseErrorAsync(409, "content.self_publish", () =>
            context
                .Publications()
                .PublishAsync(
                    Publisher,
                    version.Id,
                    version.Revision,
                    default,
                    round
                )
        );
        Equal(round, version.ApprovedReviewRequestId);
        Equal(0, context.AddedPublications.Count);
        Equal(0, context.Saves);
    }

    private static async Task PublicationAuthority()
    {
        var context = new InMemoryCourseAuthoring
        {
            CurrentActor = Publisher with
            {
                Permissions = new HashSet<string>(),
            },
        };
        await UseCaseErrorAsync(403, "access.denied", () =>
            context
                .Publications()
                .PublishAsync(
                    Publisher,
                    context.Course.Id,
                    context.Course.Revision,
                    default
                )
        );
        await UseCaseErrorAsync(403, "access.denied", () =>
            context
                .Publications()
                .CloneAsync(
                    Author,
                    context.Course.Id,
                    context.Course.Revision,
                    default
                )
        );
        await UseCaseErrorAsync(403, "access.denied", () =>
            context
                .Publications()
                .ArchiveAsync(
                    Author,
                    context.Course.Id,
                    context.Course.Revision,
                    default
                )
        );
        Equal(false, context.Events.Contains("course-id"));
        Equal(false, context.Events.Contains("security-commit"));
        Equal(0, context.Saves);
    }

    private static async Task CloneVersion()
    {
        var context = new InMemoryCourseAuthoring { LatestOwnedNumber = 2 };
        context.PreparePublished();
        var original = context.Course;
        var result = await context
            .Publications()
            .CloneAsync(Author, original.Id, original.Revision, default);
        Equal(3, result.VersionNumber);
        Equal(original.CourseId, result.CourseId);
        Equal<Guid?>(original.Id, result.BasedOnVersionId);
        Equal("Draft", result.Status);
        Equal(false, original.Id == result.Id);
        Equal(2, context.Versions.Count);
        Before(context, "security:" + Permissions.Create, "course-id");
        Before(context, "course-id", "publication:Exclusive");
        Before(context, "publication:Exclusive", "find-course");
        Before(context, "latest-owned-version", "add-version");
        Before(context, "save", "publication-commit");
        Before(context, "publication-commit", "security-commit");
    }

    private static async Task PublishSupersession()
    {
        var context = new InMemoryCourseAuthoring();
        context.PreparePublished();
        var original = context.Course;
        var oldWindow = context.Active!.Window;
        var ids = original
            .SnapshotEntityIds()
            .Distinct()
            .ToDictionary(id => id, _ => Guid.NewGuid());
        var next = original.CloneAsDraft(
            2,
            Guid.NewGuid(),
            ids,
            Now.AddHours(-12)
        );
        next.SubmitForReview(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Now.AddHours(-11),
            AuthorId
        );
        next.Approve(
            ReviewerId,
            Guid.NewGuid(),
            Now.AddHours(-10),
            next.OpenReviewRequestId
        );
        context.Versions.Add(next.Id, next);
        context.Course = next;
        context.CurrentActor = Publisher;
        var result = await context
            .Publications()
            .PublishAsync(
                Publisher,
                next.Id,
                next.Revision,
                default,
                next.ApprovedReviewRequestId,
                original.Id
            );
        Equal("Published", result.Status);
        Equal<DateTimeOffset?>(Now, oldWindow.EndedAt);
        Equal(2, context.Saves);
        Equal(true, context.ActiveWindowClosedAtSave.All(closed => closed));
        var addIndex = context.Events.IndexOf("add-publication");
        Equal(true, context.Events.IndexOf("save") < addIndex);
        Equal(true, context.Events.LastIndexOf("save") > addIndex);
        var audit = context.Audits.Single();
        Equal(EditorialReviewAction.Publish, audit.Action);
        Equal<Guid?>(oldWindow.Id, audit.PreviousPublicationId);
        Equal<Guid?>(original.Id, audit.PreviousVersionId);
        Equal(next.Id, context.AddedPublications.Single().CourseVersionId);
        Before(context, "audit:Publish", "publication-commit");
    }

    private static async Task ArchiveVersion()
    {
        var context = new InMemoryCourseAuthoring();
        context.PreparePublished();
        context.CurrentActor = Author with { Id = Guid.NewGuid() };
        await UseCaseErrorAsync(404, "content.not_found", () =>
            context
                .Publications()
                .ArchiveAsync(
                    Author,
                    context.Course.Id,
                    context.Course.Revision,
                    default
                )
        );
        Equal(0, context.Saves);
        context.CurrentActor = Author;
        var result = await context
            .Publications()
            .ArchiveAsync(
                Author,
                context.Course.Id,
                context.Course.Revision,
                default
            );
        Equal("Archived", result.Status);
        Equal<DateTimeOffset?>(Now, context.Active!.Window.EndedAt);
        Equal(EditorialReviewAction.Archive, context.Audits.Single().Action);
        Equal(1, context.Saves);
    }

    private static async Task FailedSave()
    {
        var context = new InMemoryCourseAuthoring
        {
            SaveFailure = new IOException("storage unavailable"),
        };
        await ThrowsAsync<IOException>(() =>
            context
                .Drafts()
                .AddSectionAsync(
                    Author,
                    context.Course.Id,
                    context.Course.Revision,
                    "Section",
                    null,
                    default
                )
        );
        Equal(1, context.Saves);
        Equal(false, context.Events.Contains("security-commit"));
        Equal("security-rollback", context.Events[^1]);
    }

    private static void Before(
        InMemoryCourseAuthoring context,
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
