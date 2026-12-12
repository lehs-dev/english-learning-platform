using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Retention;

namespace EStudy.Domain.UnitTests;

public sealed class CourseTests
{
    private static CourseVersion Create() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "English for travel", ProficiencyLevel.A1, Guid.NewGuid());
    [Fact]
    public void SubmitReturnEditResubmitPreservesFirstRoundAndAudit()
    {
        var c = Create();
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        var first = Guid.NewGuid();
        var at = DateTimeOffset.UnixEpoch;
        var submittedRevision = Guid.NewGuid();
        c.SubmitForReview(submittedRevision, first, at);
        var request = Assert.Single(c.ReviewRequests);
        Assert.Equal(ReviewRequestStatus.Open, request.Status);
        Assert.Equal(c.AuthorId, request.SubmissionAudit.ActorId);
        Assert.Equal(submittedRevision, request.SubmissionAudit.Revision);
        Assert.Equal(at, request.SubmittedAt);
        Assert.Throws<DomainException>(() => c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), at));
        Assert.Single(c.ReviewRequests);
        var reviewer = Guid.NewGuid();
        c.RequestChanges(reviewer, "Revise", Guid.NewGuid(), at.AddMinutes(1));
        c.AddLesson(Guid.NewGuid(), "Bye", "Say bye", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), at.AddMinutes(2));
        Assert.Equal(2, c.ReviewRequests.Count);
        Assert.Equal(ReviewRequestStatus.Returned, request.Status);
        Assert.Equal(reviewer, request.DecidedBy);
        Assert.Equal("Revise", request.Reason);
        Assert.Equal(first, request.SubmissionAudit.ReviewRequestId);
        var second = Assert.Single(c.ReviewRequests, r => r.Status == ReviewRequestStatus.Open);
        Assert.Equal(2, second.Round);
        Assert.NotEqual(first, second.Id);
    }

    [Fact]
    public void ReopeningAnApprovedVersionRequiresANewApprovalAndPreservesTheOldDecision()
    {
        var course = Create();
        var now = DateTimeOffset.UnixEpoch;
        var reviewer = Guid.NewGuid();
        var lesson = Guid.NewGuid();
        course.AddLesson(lesson, "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        course.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), now);
        course.Approve(reviewer, Guid.NewGuid(), now.AddMinutes(1));
        var approved = Assert.Single(course.ReviewRequests);

        Assert.Throws<DomainException>(() => course.ReopenApprovedForEditing(reviewer, Guid.NewGuid()));
        course.ReopenApprovedForEditing(course.AuthorId, Guid.NewGuid());
        Assert.Equal(PublicationStatus.Draft, course.Status);
        Assert.Null(course.ApprovedReviewRequestId);
        Assert.Throws<DomainException>(() => course.Publish(reviewer, now.AddMinutes(2), Guid.NewGuid(), approved.Id));

        course.EditLesson(lesson, "Greetings", "Choose an appropriate greeting", Guid.NewGuid(), Guid.NewGuid());
        course.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), now.AddMinutes(2));
        Assert.Equal(ReviewRequestStatus.Approved, approved.Status);
        Assert.Equal(reviewer, approved.DecidedBy);
        Assert.Equal(2, Assert.Single(course.ReviewRequests, request => request.Status == ReviewRequestStatus.Open).Round);
    }

    [Fact]
    public void EmptyCourseCannotBeSubmitted()
    {
        var c = Create();
        var rev = c.Revision;
        Assert.Throws<DomainException>(() => c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        Assert.Equal(PublicationStatus.Draft, c.Status);
        Assert.Equal(rev, c.Revision);
    }
    [Fact]
    public void AuthorCannotApproveOwnCourse()
    {
        var c = Create();
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        Assert.Throws<DomainException>(() => c.Approve(c.AuthorId, Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        Assert.Equal(PublicationStatus.InReview, c.Status);
    }
    [Fact]
    public void ApprovalRequiredAndPublishedVersionIsImmutable()
    {
        var c = Create();
        var reviewer = Guid.NewGuid();
        var now = DateTimeOffset.UnixEpoch;
        Assert.Throws<DomainException>(() => c.Publish(reviewer, now, Guid.NewGuid()));
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), now);
        c.Approve(reviewer, Guid.NewGuid(), now);
        c.Publish(reviewer, now, Guid.NewGuid());
        Assert.Equal(PublicationStatus.Published, c.Status);
        Assert.Throws<DomainException>(() => c.AddLesson(Guid.NewGuid(), "Other", "Other", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid()));
        Assert.Single(c.Lessons);
    }

    [Fact]
    public void DecisionsAndPublicationUseOnlyTheCurrentReviewRound()
    {
        var c = Create();
        var reviewer = Guid.NewGuid();
        var now = DateTimeOffset.UnixEpoch;
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        var first = Guid.NewGuid();
        c.SubmitForReview(Guid.NewGuid(), first, now);
        c.RequestChanges(reviewer, "Revise", Guid.NewGuid(), now.AddMinutes(1), first);
        var second = Guid.NewGuid();
        var submittedRevision = Guid.NewGuid();
        c.SubmitForReview(submittedRevision, second, now.AddMinutes(2));

        Assert.Equal(second, c.OpenReviewRequestId);
        Assert.Null(c.ApprovedReviewRequestId);
        Assert.Equal("content.review_request_mismatch",
            Assert.Throws<DomainException>(() => c.Approve(reviewer, Guid.NewGuid(), now, first)).Code);
        Assert.Equal("content.review_request_mismatch",
            Assert.Throws<DomainException>(() => c.RequestChanges(reviewer, "Revise", Guid.NewGuid(), now, first)).Code);
        Assert.Equal(submittedRevision, c.Revision);

        var approvedRevision = Guid.NewGuid();
        c.Approve(reviewer, approvedRevision, now.AddMinutes(3), second);
        Assert.Null(c.OpenReviewRequestId);
        Assert.Equal(second, c.ApprovedReviewRequestId);
        Assert.Equal("content.review_request_mismatch",
            Assert.Throws<DomainException>(() => c.Publish(reviewer, now, Guid.NewGuid(), first)).Code);
        Assert.Equal("content.self_publish",
            Assert.Throws<DomainException>(() => c.Publish(c.AuthorId, now, Guid.NewGuid(), second)).Code);
        Assert.Equal(approvedRevision, c.Revision);
        Assert.Null(c.PublishedAt);

        c.Publish(reviewer, now.AddMinutes(4), Guid.NewGuid(), second);
        Assert.Equal(PublicationStatus.Published, c.Status);
        Assert.Null(c.ApprovedReviewRequestId);
        Assert.Equal(now.AddMinutes(4), c.PublishedAt);
        var approval = Assert.Single(c.ReviewRequests, r => r.Id == second);
        Assert.Equal(approvedRevision, approval.Revision);
        Assert.Equal(reviewer, approval.DecidedBy);
    }

    [Theory]
    [InlineData(nameof(CourseVersion.Revision))]
    [InlineData(nameof(CourseVersion.ReviewerId))]
    public void PublicationRequiresApprovalEvidenceMatchingThePersistedVersion(string field)
    {
        var c = Create();
        var reviewer = Guid.NewGuid();
        var now = DateTimeOffset.UnixEpoch;
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        var requestId = Guid.NewGuid();
        c.SubmitForReview(Guid.NewGuid(), requestId, now);
        c.Approve(reviewer, Guid.NewGuid(), now.AddMinutes(1), requestId);

        SetPersistedCourseProperty(c, field, Guid.NewGuid());
        var revision = c.Revision;
        Assert.Null(c.ApprovedReviewRequestId);
        Assert.Equal("content.review_request_mismatch",
            Assert.Throws<DomainException>(() => c.Publish(reviewer, now.AddMinutes(2), Guid.NewGuid(), requestId)).Code);
        Assert.Equal(PublicationStatus.Approved, c.Status);
        Assert.Equal(revision, c.Revision);
        Assert.Null(c.PublishedAt);
    }

    [Fact]
    public void HistoricalSubmitterCannotReviewOrPublishAfterOwnershipChanges()
    {
        var c = Create();
        var reviewer = Guid.NewGuid();
        var now = DateTimeOffset.UnixEpoch;
        var formerAuthor = c.AuthorId;
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), now);
        c.RequestChanges(reviewer, "Revise", Guid.NewGuid(), now.AddMinutes(1));
        SetPersistedCourseProperty(c, nameof(CourseVersion.AuthorId), Guid.NewGuid());
        // The synthetic ownership change must record the new author's actual edit.
        c.AddSection(Guid.NewGuid(), "New owner's section", null, Guid.NewGuid());
        c.RecordContribution(c.AuthorId);
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), now.AddMinutes(2));

        Assert.Equal("content.self_review",
            Assert.Throws<DomainException>(() => c.Approve(formerAuthor, Guid.NewGuid(), now)).Code);
        Assert.Equal("content.self_review",
            Assert.Throws<DomainException>(() => c.RequestChanges(formerAuthor, "Revise", Guid.NewGuid(), now)).Code);
        c.Approve(reviewer, Guid.NewGuid(), now.AddMinutes(3));
        Assert.Equal("content.self_publish",
            Assert.Throws<DomainException>(() => c.Publish(formerAuthor, now, Guid.NewGuid())).Code);
        Assert.Equal(PublicationStatus.Approved, c.Status);
    }

    [Fact]
    public void UnknownContributorHistoryCannotBeMadeCompleteByAnEditOrNewRound()
    {
        var c = Create();
        SetPersistedCourseProperty(c, nameof(CourseVersion.ContributorProvenanceComplete), false);
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        c.RecordContribution(c.AuthorId);
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        var revision = c.Revision;
        var reviewer = Guid.NewGuid();
        Assert.Equal("content.contributor_provenance_required", Assert.Throws<DomainException>(() =>
            c.Approve(reviewer, Guid.NewGuid(), DateTimeOffset.UnixEpoch)).Code);
        Assert.Equal("content.contributor_provenance_required", Assert.Throws<DomainException>(() =>
            c.RequestChanges(reviewer, "Revise", Guid.NewGuid(), DateTimeOffset.UnixEpoch)).Code);
        Assert.Equal(revision, c.Revision);
        Assert.Equal(PublicationStatus.InReview, c.Status);
    }

    [Fact]
    public void LegacyReturnAllowsResubmissionWithoutInventingReviewEvidence()
    {
        var c = Create();
        var reviewer = Guid.NewGuid();
        var now = DateTimeOffset.UnixEpoch;
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        SetPersistedCourseProperty(c, nameof(CourseVersion.Status), PublicationStatus.InReview);
        var revision = c.Revision;

        Assert.Equal("content.review_round_required",
            Assert.Throws<DomainException>(() => c.Approve(reviewer, Guid.NewGuid(), now)).Code);
        Assert.Equal("content.review_request_mismatch",
            Assert.Throws<DomainException>(() => c.RequestChanges(reviewer, "Revise", Guid.NewGuid(), now, Guid.NewGuid())).Code);
        Assert.Equal(revision, c.Revision);

        c.RequestChanges(reviewer, "Revise", Guid.NewGuid(), now);
        Assert.Empty(c.ReviewRequests);
        Assert.Equal(PublicationStatus.ChangesRequested, c.Status);
        Assert.Equal(reviewer, c.ReviewerId);
        Assert.Equal("Revise", c.ReviewNote);
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), now.AddMinutes(1));
        Assert.Equal(1, Assert.Single(c.ReviewRequests).Round);
    }

    [Fact]
    public void LegacyApprovedVersionCannotBePublishedWithoutADurableRound()
    {
        var c = Create();
        var reviewer = Guid.NewGuid();
        var revision = c.Revision;
        SetPersistedCourseProperty(c, nameof(CourseVersion.Status), PublicationStatus.Approved);
        SetPersistedCourseProperty(c, nameof(CourseVersion.ReviewerId), reviewer);

        Assert.Null(c.ApprovedReviewRequestId);
        Assert.Equal("content.review_round_required", Assert.Throws<DomainException>(() =>
            c.Publish(reviewer, DateTimeOffset.UnixEpoch, Guid.NewGuid())).Code);
        Assert.Equal(revision, c.Revision);
        Assert.Equal(PublicationStatus.Approved, c.Status);
        Assert.Null(c.PublishedAt);
    }

    // Restore historical states with no public command that could create them today.
    private static void SetPersistedCourseProperty(CourseVersion course, string field, object value) =>
        typeof(CourseVersion).GetProperty(field)!.SetValue(course, value);

    [Fact]
    public void ReviewReturnNeedsReasonAndAllowsResubmission()
    {
        var c = Create();
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        var reviewer = Guid.NewGuid();
        Assert.Throws<DomainException>(() => c.RequestChanges(reviewer, " ", Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        c.RequestChanges(reviewer, "Add another lesson", Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        c.AddLesson(Guid.NewGuid(), "Bye", "Say bye", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        Assert.Null(c.ReviewNote);
        Assert.Equal(2, c.Lessons.Count);
    }
    [Fact]
    public void CreateWithSummaryObjectiveAndTopics()
    {
        var c = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "English for travel", ProficiencyLevel.A1, Guid.NewGuid(),
            "  Travel English  ", "Introduce yourself", [Topic.FromSlug("speaking"), Topic.FromSlug("Travel")]);
        Assert.Equal(PublicationStatus.Draft, c.Status);
        Assert.Equal("Travel English", c.Summary);
        Assert.Equal("Introduce yourself", c.Objective);
        Assert.Equal(["speaking", "travel"], c.Topics.Select(t => t.Slug));
        Assert.Equal(["Speaking", "Travel"], c.Topics.Select(t => t.Name));
    }
    [Fact]
    public void EmptySummaryAndObjectiveBecomeNull()
    {
        var c = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "English for travel", ProficiencyLevel.A1, Guid.NewGuid(), "   ", "", []);
        Assert.Null(c.Summary);
        Assert.Null(c.Objective);
        Assert.Empty(c.Topics);
    }
    [Fact]
    public void SummaryOver2000CharsIsRejected()
    {
        Assert.Throws<DomainException>(() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid(), new string('x', 2001)));
    }
    [Fact]
    public void ObjectiveOver1000CharsIsRejected()
    {
        Assert.Throws<DomainException>(() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid(), null, new string('x', 1001)));
    }
    [Fact]
    public void UnknownTopicIsRejected()
    {
        Assert.Throws<DomainException>(() => Topic.FromSlug("cooking"));
        Assert.False(Topic.TryFromSlug("cooking", out _));
        Assert.True(Topic.TryFromSlug("  Speaking ", out var topic));
        Assert.Equal("speaking", topic.Slug);
    }
    [Fact]
    public void MoreThanThreeTopicsIsRejected()
    {
        var topics = new[] { "grammar", "vocabulary", "speaking", "listening" }.Select(Topic.FromSlug).ToArray();
        Assert.Throws<DomainException>(() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid(), null, null, topics));
    }
    [Fact]
    public void DuplicateTopicsAreRejected()
    {
        Assert.Throws<DomainException>(() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid(), null, null, [Topic.FromSlug("grammar"), Topic.FromSlug("Grammar")]));
    }
    [Fact]
    public void AddingLessonUpdatesRootRevision()
    {
        var c = Create();
        var next = Guid.NewGuid();
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", next, null, Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal(next, c.Revision);
    }
    [Fact]
    public void AddLessonWithoutSectionCreatesDefaultSection()
    {
        var c = Create();
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        Assert.Single(c.Sections);
        var s = c.Sections[0];
        Assert.True(s.IsDefault);
        Assert.Equal(Section.DefaultTitle, s.Title);
        Assert.Equal(1, s.Position);
        Assert.Single(s.Lessons);
        Assert.Equal(s.Id, c.Lessons[0].SectionId);
        Assert.Equal(1, c.Lessons[0].Position);
    }
    [Fact]
    public void AddSectionAndAddLessonIntoIt()
    {
        var c = Create();
        var sectionId = Guid.NewGuid();
        c.AddSection(sectionId, "Basics", "Start here", Guid.NewGuid());
        Assert.Equal(1, c.Sections[0].Position);
        Assert.False(c.Sections[0].IsDefault);
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), sectionId, Guid.NewGuid(), Guid.NewGuid());
        Assert.Single(c.Sections);
        Assert.Single(c.Sections[0].Lessons);
        Assert.Equal(sectionId, c.Lessons[0].SectionId);
    }
    [Fact]
    public void RenameSectionUpdatesTitleAndObjective()
    {
        var c = Create();
        var sectionId = Guid.NewGuid();
        c.AddSection(sectionId, "Basics", null, Guid.NewGuid());
        c.RenameSection(sectionId, "  Getting started ", "Greetings", Guid.NewGuid());
        Assert.Equal("Getting started", c.Sections[0].Title);
        Assert.Equal("Greetings", c.Sections[0].Objective);
        Assert.Throws<DomainException>(() => c.RenameSection(sectionId, " ", null, Guid.NewGuid()));
        Assert.Throws<DomainException>(() => c.RenameSection(Guid.NewGuid(), "Other", null, Guid.NewGuid()));
    }
    [Fact]
    public void EditLessonUpdatesTitleAndInstruction()
    {
        var c = Create();
        var lessonId = Guid.NewGuid();
        c.AddLesson(lessonId, "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        c.EditLesson(lessonId, "Hi", "Say hi", Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal("Hi", c.Lessons[0].Title);
        Assert.Equal("{\"text\":\"Say hi\"}", c.Lessons[0].Blocks[0].Payload);
        var ex = Assert.Throws<DomainException>(() => c.EditLesson(Guid.NewGuid(), "X", "Y", Guid.NewGuid(), Guid.NewGuid()));
        Assert.Equal("content.not_found", ex.Code);
    }
    [Fact]
    public void ReorderSectionsReassignsPositions()
    {
        var c = Create();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        c.AddSection(first, "One", null, Guid.NewGuid());
        c.AddSection(second, "Two", null, Guid.NewGuid());
        c.ReorderSections([second, first], Guid.NewGuid());
        Assert.Equal([second, first], c.Sections.Select(s => s.Id));
        Assert.Equal([1, 2], c.Sections.Select(s => s.Position));
    }
    [Fact]
    public void ReorderLessonsReassignsPositionsWithinSection()
    {
        var c = Create();
        var sectionId = Guid.NewGuid();
        c.AddSection(sectionId, "Basics", null, Guid.NewGuid());
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var d = Guid.NewGuid();
        c.AddLesson(a, "A", "a", Guid.NewGuid(), sectionId, Guid.NewGuid(), Guid.NewGuid());
        c.AddLesson(b, "B", "b", Guid.NewGuid(), sectionId, Guid.NewGuid(), Guid.NewGuid());
        c.AddLesson(d, "D", "d", Guid.NewGuid(), sectionId, Guid.NewGuid(), Guid.NewGuid());
        c.ReorderLessons(sectionId, [d, a, b], Guid.NewGuid());
        Assert.Equal([d, a, b], c.Sections[0].Lessons.Select(l => l.Id));
        Assert.Equal([1, 2, 3], c.Sections[0].Lessons.Select(l => l.Position));
    }
    [Fact]
    public void MoveLessonAcrossSectionsRenumbersBoth()
    {
        var c = Create();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        c.AddSection(a, "A", null, Guid.NewGuid());
        c.AddSection(b, "B", null, Guid.NewGuid());
        var one = Guid.NewGuid();
        var two = Guid.NewGuid();
        var three = Guid.NewGuid();
        c.AddLesson(one, "One", "1", Guid.NewGuid(), a, Guid.NewGuid(), Guid.NewGuid());
        c.AddLesson(two, "Two", "2", Guid.NewGuid(), a, Guid.NewGuid(), Guid.NewGuid());
        c.AddLesson(three, "Three", "3", Guid.NewGuid(), b, Guid.NewGuid(), Guid.NewGuid());
        c.MoveLesson(two, b, 1, Guid.NewGuid());
        Assert.Equal([one], c.Sections[0].Lessons.Select(l => l.Id));
        Assert.Equal([1], c.Sections[0].Lessons.Select(l => l.Position));
        Assert.Equal([two, three], c.Sections[1].Lessons.Select(l => l.Id));
        Assert.Equal([1, 2], c.Sections[1].Lessons.Select(l => l.Position));
        Assert.Equal(b, c.Lessons.First(l => l.Id == two).SectionId);
    }
    [Fact]
    public void ReorderWithMissingIdIsRejectedWithoutChange()
    {
        var c = Create();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        c.AddSection(first, "One", null, Guid.NewGuid());
        c.AddSection(second, "Two", null, Guid.NewGuid());
        var ex = Assert.Throws<DomainException>(() => c.ReorderSections([first], Guid.NewGuid()));
        Assert.Equal("content.invalid_order", ex.Code);
        Assert.Equal([first, second], c.Sections.Select(s => s.Id));
        Assert.Throws<DomainException>(() => c.MoveLesson(Guid.NewGuid(), first, null, Guid.NewGuid()));
    }
    [Fact]
    public void SectionOperationsAreBlockedWhenLocked()
    {
        var c = Create();
        c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        Assert.Throws<DomainException>(() => c.AddSection(Guid.NewGuid(), "More", null, Guid.NewGuid()));
        Assert.Throws<DomainException>(() => c.EditLesson(c.Lessons[0].Id, "X", "Y", Guid.NewGuid(), Guid.NewGuid()));
    }
    [Theory]
    [InlineData(RecallRating.Again, 0, 10)]
    [InlineData(RecallRating.Hard, 1, 4320)]
    [InlineData(RecallRating.Good, 3, 20160)]
    [InlineData(RecallRating.Easy, 4, 43200)]
    public void ReviewUsesExplicitTime(RecallRating rating, int stage, int minutes)
    {
        var now = DateTimeOffset.UnixEpoch;
        var result = new ReviewSchedule(2, now).Rate(rating, now);
        Assert.Equal(stage, result.Stage);
        Assert.Equal(now.AddMinutes(minutes), result.DueAt);
    }
    private static (CourseVersion c, Guid lessonId) WithLesson()
    {
        var c = Create();
        var lessonId = Guid.NewGuid();
        c.AddLesson(lessonId, "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        return (c, lessonId);
    }
    private const string McqPrompt = """{"prompt":"What is 2 + 2?","options":[{"id":"a","text":"3"},{"id":"b","text":"4"}]}""";
    private const string McqAnswer = """{"correctOptionIds":["b"]}""";
    private const string FillPrompt = """{"prompt":"The cat ___ on the mat."}""";
    private const string FillAnswer = """{"acceptedAnswers":[["sat","sits"]]}""";
    private const string TypingPrompt = """{"prompt":"Say hello in Vietnamese."}""";
    private const string TypingAnswer = """{"expected":"Xin chào"}""";
    [Fact]
    public void AddLessonCreatesFirstInstructionBlock()
    {
        var (c, lessonId) = WithLesson();
        var lesson = c.Lessons.First(l => l.Id == lessonId);
        Assert.Single(lesson.Blocks);
        var block = lesson.Blocks[0];
        Assert.Equal(BlockType.Instruction, block.Type);
        Assert.Equal(1, block.Position);
        Assert.Equal("instruction/1", block.SchemaVersion);
        Assert.Equal("""{"text":"Say hello"}""", block.Payload);
        Assert.Null(block.Exercise);
    }
    [Fact]
    public void AddExerciseCreatesBlockAndExercise()
    {
        var (c, lessonId) = WithLesson();
        c.AddExercise(lessonId, ExerciseType.Mcq, McqPrompt, McqAnswer, "Well done.", 5, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var lesson = c.Lessons.First(l => l.Id == lessonId);
        Assert.Equal(2, lesson.Blocks.Count);
        var block = lesson.Blocks[1];
        Assert.Equal(BlockType.Exercise, block.Type);
        Assert.Equal(2, block.Position);
        Assert.Equal("mcq/1", block.SchemaVersion);
        Assert.NotNull(block.Exercise);
        Assert.Equal("mcq/1", block.Exercise!.EvaluatorVersion);
        Assert.Equal(McqAnswer, block.Exercise.AnswerJson);
        Assert.Equal("Well done.", block.Exercise.Feedback);
        Assert.True(block.Exercise.Required);
        Assert.Equal(5, block.Exercise.MaxPoints);
    }
    [Fact]
    public void AddExerciseAcceptsFillBlankAndTyping()
    {
        var (c, lessonId) = WithLesson();
        c.AddExercise(lessonId, ExerciseType.FillBlank, FillPrompt, FillAnswer, null, 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        c.AddExercise(lessonId, ExerciseType.Typing, TypingPrompt, TypingAnswer, null, 2, false, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var blocks = c.Lessons.First(l => l.Id == lessonId).Blocks;
        Assert.Equal(["instruction/1", "fill-blank/1", "typing/1"], blocks.Select(b => b.SchemaVersion));
        Assert.False(blocks[2].Exercise!.Required);
        Assert.Equal(2, blocks[2].Exercise!.MaxPoints);
    }
    [Theory]
    [InlineData("""{"prompt":"Pick one.","options":[{"id":"a","text":"Only"}]}""", """{"correctOptionIds":["a"]}""")]
    [InlineData(McqPrompt, """{"correctOptionIds":["z"]}""")]
    [InlineData(McqPrompt, """{"correctOptionIds":[]}""")]
    [InlineData(McqPrompt, "null")]
    [InlineData(McqPrompt, "[]")]
    [InlineData(McqPrompt, "42")]
    [InlineData(McqPrompt, "true")]
    [InlineData(McqPrompt, "{}")]
    [InlineData(McqPrompt, "\"text\"")]
    [InlineData("""not json""", McqAnswer)]
    public void AddExerciseRejectsInvalidMcq(string prompt, string answer)
    {
        var (c, lessonId) = WithLesson();
        var rev = c.Revision;
        var ex = Assert.Throws<DomainException>(() => c.AddExercise(lessonId, ExerciseType.Mcq, prompt, answer, null, 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
        Assert.Equal("content.invalid_exercise", ex.Code);
        Assert.Single(c.Lessons.First(l => l.Id == lessonId).Blocks);
        Assert.Equal(rev, c.Revision);
    }
    [Theory]
    [InlineData("""{"prompt":"No blank here."}""", FillAnswer)]
    [InlineData(FillPrompt, """{"acceptedAnswers":[["sat"],["sits"]]}""")]
    [InlineData(FillPrompt, """{"acceptedAnswers":[[]]}""")]
    [InlineData(FillPrompt, "null")]
    [InlineData(FillPrompt, "[]")]
    [InlineData(FillPrompt, "42")]
    [InlineData(FillPrompt, "false")]
    [InlineData(FillPrompt, "{}")]
    [InlineData(FillPrompt, "\"text\"")]
    public void AddExerciseRejectsInvalidFillBlank(string prompt, string answer)
    {
        var (c, lessonId) = WithLesson();
        var rev = c.Revision;
        var ex = Assert.Throws<DomainException>(() => c.AddExercise(lessonId, ExerciseType.FillBlank, prompt, answer, null, 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
        Assert.Equal("content.invalid_exercise", ex.Code);
        Assert.Single(c.Lessons.First(l => l.Id == lessonId).Blocks);
        Assert.Equal(rev, c.Revision);
    }
    [Fact]
    public void AddExerciseRejectsInvalidTypingAndPoints()
    {
        var (c, lessonId) = WithLesson();
        Assert.Equal("content.invalid_exercise", Assert.Throws<DomainException>(() => c.AddExercise(lessonId, ExerciseType.Typing, TypingPrompt, """{"expected":"  "}""", null, 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())).Code);
        Assert.Equal("content.invalid_exercise", Assert.Throws<DomainException>(() => c.AddExercise(lessonId, ExerciseType.Typing, TypingPrompt, TypingAnswer, null, 0, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())).Code);
        Assert.Equal("content.invalid_exercise", Assert.Throws<DomainException>(() => c.AddExercise(lessonId, ExerciseType.Typing, TypingPrompt, TypingAnswer, null, 101, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())).Code);
        Assert.Equal("content.invalid_exercise", Assert.Throws<DomainException>(() => c.AddExercise(lessonId, (ExerciseType)99, TypingPrompt, TypingAnswer, null, 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())).Code);
        Assert.Single(c.Lessons.First(l => l.Id == lessonId).Blocks);
    }
    [Fact]
    public void AddInstructionBlockAppends()
    {
        var (c, lessonId) = WithLesson();
        c.AddInstructionBlock(lessonId, "Read again.", Guid.NewGuid(), Guid.NewGuid());
        var blocks = c.Lessons.First(l => l.Id == lessonId).Blocks;
        Assert.Equal(2, blocks.Count);
        Assert.Equal(2, blocks[1].Position);
        Assert.Equal("""{"text":"Read again."}""", blocks[1].Payload);
    }
    [Fact]
    public void AddExerciseToMissingLessonIsNotFound()
    {
        var c = Create();
        var ex = Assert.Throws<DomainException>(() => c.AddExercise(Guid.NewGuid(), ExerciseType.Mcq, McqPrompt, McqAnswer, null, 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
        Assert.Equal("content.not_found", ex.Code);
    }
    [Fact]
    public void ExerciseOperationsAreBlockedWhenLocked()
    {
        var (c, lessonId) = WithLesson();
        c.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        Assert.Throws<DomainException>(() => c.AddExercise(lessonId, ExerciseType.Mcq, McqPrompt, McqAnswer, null, 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
        Assert.Throws<DomainException>(() => c.AddInstructionBlock(lessonId, "More.", Guid.NewGuid(), Guid.NewGuid()));
    }
}
