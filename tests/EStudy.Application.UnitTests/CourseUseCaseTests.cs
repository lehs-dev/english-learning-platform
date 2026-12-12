using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.UnitTests;

public sealed class CourseUseCaseTests
{
    [Fact]
    public async Task LinkedAndHistoricalContributorsCannotDecideOrPublish()
    {
        var store = new Store();
        var service = Service(store);
        var owner = Creator();
        var editor = Guid.NewGuid();
        var reviewer = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.Review, Permissions.Approve, Permissions.Publish });
        var c = await service.CreateAsync(owner, "Travel", "A1", default);
        c = await service.AddLessonAsync(owner, c.Id, c.Revision, "Hello", "Say hello", default);
        store.Course!.RecordContribution(editor);
        c = await service.SubmitAsync(owner, c.Id, c.Revision, default);
        var historical = new Actor(editor, new HashSet<string> { Permissions.AdminAccess, Permissions.Review, Permissions.Approve, Permissions.Publish });
        var denied = await Assert.ThrowsAsync<UseCaseException>(() => service.ApproveAsync(historical, c.Id, c.Revision, default));
        Assert.Equal("content.self_review", denied.Code);
        store.Links[reviewer.Id] = editor;
        denied = await Assert.ThrowsAsync<UseCaseException>(() => service.ReturnAsync(reviewer, c.Id, c.Revision, "Reason", default));
        Assert.Equal("content.self_review", denied.Code);
        store.Links.Clear();
        c = await service.ApproveAsync(reviewer, c.Id, c.Revision, default);
        store.Links[reviewer.Id] = owner.Id;
        denied = await Assert.ThrowsAsync<UseCaseException>(() => service.PublishAsync(reviewer, c.Id, c.Revision, default));
        Assert.Equal("content.self_publish", denied.Code);
        Assert.Equal(PublicationStatus.Approved, store.Course.Status);
        store.Links.Clear();
        var publisher = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.Review, Permissions.Approve, Permissions.Publish });
        Assert.Equal("Published", (await service.PublishAsync(publisher, c.Id, c.Revision, default)).Status);
        Assert.Contains(store.Course.Contributors, x => x.UserId == editor);
    }

    [Fact]
    public async Task SubmitRequiresCurrentGrantOwnerAndRevision()
    {
        var store = new Store();
        var service = Service(store);
        var owner = Creator();
        var c = await service.CreateAsync(owner, "Travel", "A1", default);
        c = await service.AddLessonAsync(owner, c.Id, c.Revision, "Hello", "Say hello", default);
        var commits = store.Commits;
        var denied = await Assert.ThrowsAsync<UseCaseException>(() => service.SubmitAsync(new Actor(owner.Id, new HashSet<string>()), c.Id, c.Revision, default));
        Assert.Equal(403, denied.Status);
        var foreign = await Assert.ThrowsAsync<UseCaseException>(() => service.SubmitAsync(Creator(), c.Id, c.Revision, default));
        Assert.Equal(404, foreign.Status);
        var stale = await Assert.ThrowsAsync<UseCaseException>(() => service.SubmitAsync(owner, c.Id, Guid.NewGuid(), default));
        Assert.Equal(409, stale.Status);
        Assert.Equal(commits, store.Commits);
        Assert.Empty(store.Course!.ReviewRequests);
        Assert.Equal(PublicationStatus.Draft, store.Course.Status);
        await service.SubmitAsync(owner, c.Id, c.Revision, default);
        Assert.Equal(commits + 1, store.Commits);
        Assert.Single(store.Course.ReviewRequests);
    }

    [Fact]
    public async Task LearnerCannotCreateCourse()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CreateAsync(new Actor(Guid.NewGuid(), new HashSet<string>()), "Travel", "A1", default));
        Assert.Equal(403, ex.Status);
        Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CreatorCannotModifyAnotherCreatorsCourse()
    {
        var store = new Store();
        var service = Service(store);
        var c = await service.CreateAsync(Creator(), "Travel", "A1", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddLessonAsync(Creator(), c.Id, c.Revision, "Hello", "Say hello", default));
        Assert.Equal(404, ex.Status);
        Assert.Equal(1, store.Commits);
    }
    [Fact]
    public async Task StaleRevisionDoesNotMutate()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddLessonAsync(actor, c.Id, Guid.NewGuid(), "Hello", "Say hello", default));
        Assert.Equal(409, ex.Status);
        Assert.Empty(store.Course!.Lessons);
    }
    [Fact]
    public async Task CreateWithSummaryObjectiveAndTopics()
    {
        var store = new Store();
        var service = Service(store);
        var c = await service.CreateAsync(Creator(), "Travel", "A1", default, "  Travel English  ", "Introduce yourself", ["speaking", "Travel"]);
        Assert.Equal("Travel English", c.Summary);
        Assert.Equal("Introduce yourself", c.Objective);
        Assert.Equal(["speaking", "travel"], c.Topics!.Select(t => t.Slug));
        Assert.Equal(1, store.Commits);
    }
    [Fact]
    public async Task CreateWithUnknownTopicIsRejectedWithoutCommit()
    {
        var store = new Store();
        var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, null, null, ["cooking"]));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_topic", ex.Code);
        Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CreateWithMoreThanThreeTopicsIsRejectedWithoutCommit()
    {
        var store = new Store();
        var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, null, null, ["grammar", "vocabulary", "speaking", "listening"]));
        Assert.Equal(400, ex.Status);
        Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CreateWithDuplicateTopicsIsRejectedWithoutCommit()
    {
        var store = new Store();
        var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, null, null, ["grammar", "Grammar"]));
        Assert.Equal(400, ex.Status);
        Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CreateWithTooLongSummaryIsRejectedWithoutCommit()
    {
        var store = new Store();
        var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, new string('x', 2001)));
        Assert.Equal(400, ex.Status);
        Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CatalogRejectsInvalidLevel()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CatalogAsync("X9", null, 1, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_level", ex.Code);
    }
    [Fact]
    public async Task CatalogRejectsNumericLevel()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CatalogAsync("0", null, 1, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_level", ex.Code);
    }
    [Fact]
    public async Task CatalogRejectsCombinedLevel()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CatalogAsync("A1,A2", null, 1, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_level", ex.Code);
    }
    [Fact]
    public async Task CatalogPassesLevelAndSearchToQuery()
    {
        var store = new Store();
        var page = await Service(store).CatalogAsync("b1", "  Travel  ", 0, default, "  TRAVEL  ");
        Assert.Equal(ProficiencyLevel.B1, store.LastFilter!.Level);
        Assert.Equal("Travel", store.LastFilter.Search);
        Assert.Equal("travel", store.LastFilter.TopicSlug);
        Assert.Equal(0, store.Commits);
        Assert.Equal(1, store.LastFilter.Page);
        Assert.Same(store.Page, page);
    }
    [Theory]
    [InlineData("unknown")]
    [InlineData("grammar,travel")]
    [InlineData("travel/grammar")]
    public async Task CatalogRejectsInvalidTopicBeforeQuery(string topic)
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CatalogAsync(null, null, 1, default, topic));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_topic", ex.Code);
        Assert.Null(store.LastFilter);
        Assert.Equal(0, store.Commits);
    }
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CatalogTreatsEmptyTopicAsNoFilter(string? topic)
    {
        var store = new Store();
        await Service(store).CatalogAsync(null, null, 1001, default, topic);
        Assert.Null(store.LastFilter!.TopicSlug);
        Assert.Equal(1000, store.LastFilter.Page);
        Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CatalogRejectsOverlongSearch()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CatalogAsync(null, new string('a', 161), 1, default));
        Assert.Equal(400, ex.Status);
    }
    [Fact]
    public async Task PreviewMissingCourseReturns404()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).PreviewAsync(Guid.NewGuid(), default));
        Assert.Equal(404, ex.Status);
        Assert.Equal("content.not_found", ex.Code);
    }
    [Fact]
    public async Task PreviewReturnsPublishedCourse()
    {
        var store = new Store();
        var id = Guid.NewGuid();
        store.Preview = new CoursePreview(id, Guid.NewGuid(), "Travel", "B1", null, [new PreviewLessonDto(Guid.NewGuid(), "Hello", 1)]);
        var preview = await Service(store).PreviewAsync(id, default);
        Assert.Equal("Travel", preview.Title);
        Assert.Single(preview.Lessons);
        Assert.Equal("Hello", preview.Lessons[0].Title);
    }
    [Fact]
    public async Task PreviewNormalizesKnownTopicAndDeniesOtherTopic()
    {
        var id = Guid.NewGuid();
        var store = new Store
        {
            Preview = new CoursePreview(id, Guid.NewGuid(), "Agreement", "A1", null, []),
            PreviewTopic = "grammar"
        };
        var service = Service(store);

        Assert.Equal(store.Preview, await service.PreviewAsync(id, default, " Grammar "));
        var mismatch = await Assert.ThrowsAsync<UseCaseException>(() => service.PreviewAsync(id, default, "speaking"));
        Assert.Equal((404, "content.not_found"), (mismatch.Status, mismatch.Code));
        var unknown = await Assert.ThrowsAsync<UseCaseException>(() => service.PreviewAsync(id, default, "custom"));
        Assert.Equal((400, "content.invalid_topic"), (unknown.Status, unknown.Code));
    }
    [Fact]
    public async Task AdminWithoutApprovePermissionCannotApprove()
    {
        var store = new Store();
        var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.ApproveAsync(new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.Review }), Guid.NewGuid(), Guid.NewGuid(), default));
        Assert.Equal(403, ex.Status);
        Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task AddLessonWithoutSectionGoesToDefaultSection()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var updated = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        Assert.Single(updated.Sections!);
        Assert.True(updated.Sections![0].IsDefault);
        Assert.Equal("Bài học", updated.Sections![0].Title);
        Assert.Single(updated.Sections![0].Lessons);
        Assert.Equal(updated.Sections![0].Id, updated.Lessons[0].SectionId);
        Assert.Equal(2, store.Commits);
    }
    [Fact]
    public async Task AddSectionAndRenameSection()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withSection = await service.AddSectionAsync(actor, c.Id, c.Revision, "Basics", "Start here", default);
        Assert.Single(withSection.Sections!);
        Assert.Equal("Basics", withSection.Sections![0].Title);
        Assert.Equal("Start here", withSection.Sections![0].Objective);
        var renamed = await service.RenameSectionAsync(actor, c.Id, withSection.Sections![0].Id, withSection.Revision, "Getting started", null, default);
        Assert.Equal("Getting started", renamed.Sections![0].Title);
        Assert.Null(renamed.Sections![0].Objective);
        Assert.Equal(3, store.Commits);
    }
    [Fact]
    public async Task ReorderSectionsWithWrongListIsRejectedWithoutCommit()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var first = await service.AddSectionAsync(actor, c.Id, c.Revision, "One", null, default);
        var second = await service.AddSectionAsync(actor, first.Id, first.Revision, "Two", null, default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.ReorderSectionsAsync(actor, c.Id, second.Revision, [second.Sections![0].Id], default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_order", ex.Code);
        Assert.Equal(3, store.Commits);
        Assert.Equal(["One", "Two"], store.Course!.Sections.Select(s => s.Title));
    }
    [Fact]
    public async Task MoveLessonAcrossSections()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var sectionId = withLesson.Sections![0].Id;
        var withSection = await service.AddSectionAsync(actor, c.Id, withLesson.Revision, "Basics", null, default);
        var targetId = withSection.Sections!.First(s => s.Title == "Basics").Id;
        var withSecond = await service.AddLessonAsync(actor, c.Id, withSection.Revision, "Bye", "Say bye", default, sectionId: targetId);
        var moved = await service.MoveLessonAsync(actor, c.Id, withSecond.Lessons.First(l => l.Title == "Bye").Id, withSecond.Revision, sectionId, 1, default);
        Assert.Equal(["Bye", "Hello"], moved.Sections!.First(s => s.Id == sectionId).Lessons.Select(l => l.Title));
        Assert.Empty(moved.Sections!.First(s => s.Id == targetId).Lessons);
    }
    [Fact]
    public async Task EditLessonOnMissingLessonReturns404()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.EditLessonAsync(actor, c.Id, Guid.NewGuid(), c.Revision, "X", "Y", default));
        Assert.Equal(404, ex.Status);
        Assert.Equal("content.not_found", ex.Code);
        Assert.Equal(1, store.Commits);
    }
    [Fact]
    public async Task AddLessonIntoMissingSectionReturns404()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default, sectionId: Guid.NewGuid()));
        Assert.Equal(404, ex.Status);
        Assert.Equal("content.not_found", ex.Code);
        Assert.Equal(1, store.Commits);
    }
    [Fact]
    public async Task AddExerciseCreatesBlock()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var lessonId = withLesson.Lessons[0].Id;
        var prompt = """{"prompt":"What is 2 + 2?","options":[{"id":"a","text":"3"},{"id":"b","text":"4"}]}""";
        var result = await service.AddExerciseAsync(actor, c.Id, lessonId, withLesson.Revision, "mcq", prompt, """{"correctOptionIds":["b"]}""", "Well done.", 5, true, default);
        var blocks = result.Lessons[0].Blocks;
        Assert.Equal(2, blocks.Count);
        Assert.Equal("Instruction", blocks[0].Type);
        Assert.Equal("Say hello", blocks[0].Payload.GetProperty("text").GetString());
        Assert.Equal("Exercise", blocks[1].Type);
        Assert.Equal("mcq/1", blocks[1].SchemaVersion);
        Assert.Equal("mcq", blocks[1].Exercise!.Type);
        Assert.Equal("b", blocks[1].Exercise!.Answer.GetProperty("correctOptionIds")[0].GetString());
        Assert.Equal("Well done.", blocks[1].Exercise!.Feedback);
        Assert.True(blocks[1].Exercise!.Required);
        Assert.Equal(5, blocks[1].Exercise!.MaxPoints);
        Assert.Equal(3, store.Commits);
    }
    [Fact]
    public async Task AddExerciseDefaultsPointsAndRequired()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var result = await service.AddExerciseAsync(actor, c.Id, withLesson.Lessons[0].Id, withLesson.Revision, "typing", """{"prompt":"Say hello."}""", """{"expected":"Xin chào"}""", null, null, null, default);
        Assert.Equal(1, result.Lessons[0].Blocks[1].Exercise!.MaxPoints);
        Assert.True(result.Lessons[0].Blocks[1].Exercise!.Required);
    }
    [Fact]
    public async Task AddExerciseWithInvalidSchemaIsRejectedWithoutCommit()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddExerciseAsync(actor, c.Id, withLesson.Lessons[0].Id, withLesson.Revision, "mcq",
            """{"prompt":"Pick one.","options":[{"id":"a","text":"Only"}]}""", """{"correctOptionIds":["a"]}""", null, null, null, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_exercise", ex.Code);
        Assert.Equal(2, store.Commits);
        Assert.Single(store.Course!.Lessons[0].Blocks);
    }
    [Fact]
    public async Task AddExerciseWithUnknownTypeIsRejected()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddExerciseAsync(actor, c.Id, withLesson.Lessons[0].Id, withLesson.Revision, "ordering",
            """{"prompt":"Order them.","items":["a","b"]}""", """{"order":["a","b"]}""", null, null, null, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_exercise", ex.Code);
        Assert.Equal(2, store.Commits);
    }
    [Fact]
    public async Task AddExerciseToMissingLessonReturns404()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddExerciseAsync(actor, c.Id, Guid.NewGuid(), c.Revision, "mcq",
            """{"prompt":"Q?","options":[{"id":"a","text":"1"},{"id":"b","text":"2"}]}""", """{"correctOptionIds":["a"]}""", null, null, null, default));
        Assert.Equal(404, ex.Status);
        Assert.Equal("content.not_found", ex.Code);
        Assert.Equal(1, store.Commits);
    }
    [Fact]
    public async Task AddInstructionBlockAppends()
    {
        var store = new Store();
        var service = Service(store);
        var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var result = await service.AddInstructionBlockAsync(actor, c.Id, withLesson.Lessons[0].Id, withLesson.Revision, "Read again.", default);
        Assert.Equal(2, result.Lessons[0].Blocks.Count);
        Assert.Equal("Read again.", result.Lessons[0].Blocks[1].Payload.GetProperty("text").GetString());
        Assert.Equal(3, store.Commits);
    }
    [Fact]
    public async Task IndependentApprovalAndPublicationStageOneAuditPerAcceptedRevision()
    {
        var store = new Store();
        var service = Service(store);
        var author = Creator();
        var admin = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.Approve, Permissions.Publish });
        var course = await service.CreateAsync(author, "Travel", "A1", default);
        course = await service.AddLessonAsync(author, course.Id, course.Revision, "Hello", "Say hello", default);
        course = await service.SubmitAsync(author, course.Id, course.Revision, default);
        var submittedRevision = course.Revision;
        var round = Assert.Single(store.Course!.ReviewRequests).Id;

        var wrongRound = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.ApproveAsync(admin, course.Id, submittedRevision, default, Guid.NewGuid()));
        Assert.Equal("content.review_request_mismatch", wrongRound.Code);
        Assert.Empty(store.Reviews);

        var approved = await service.ApproveAsync(admin, course.Id, submittedRevision, default, round);
        var approval = Assert.Single(store.Reviews);
        Assert.Equal((admin.Id, CourseReviewAction.Approve, course.Id, round, submittedRevision, approved.Revision),
            (approval.ActorId, approval.Action, approval.VersionId, approval.ReviewRequestId!.Value, approval.ExpectedRevision, approval.Revision));
        var dualRoleAuthor = new Actor(author.Id, admin.Permissions);
        var denied = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.PublishAsync(dualRoleAuthor, course.Id, approved.Revision, default, round));
        Assert.Equal("content.self_publish", denied.Code);
        Assert.Single(store.Reviews);

        var stalePredecessor = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.PublishAsync(admin, course.Id, approved.Revision, default, round, Guid.NewGuid()));
        Assert.Equal("content.publication_changed", stalePredecessor.Code);
        Assert.Null(store.Active);
        Assert.Single(store.Reviews);

        var published = await service.PublishAsync(admin, course.Id, approved.Revision, default, round);
        Assert.Equal(5, store.Commits);
        var publication = Assert.IsType<PublicationWindow>(store.Active);
        Assert.Equal(published.Id, publication.CourseVersionId);
        Assert.Collection(store.Reviews, item => Assert.Equal(approval, item), item =>
        {
            Assert.Equal(CourseReviewAction.Publish, item.Action);
            Assert.Equal(approved.Revision, item.ExpectedRevision);
            Assert.Equal(published.Revision, item.Revision);
            Assert.Equal(round, item.ReviewRequestId);
            Assert.Equal(publication.Id, item.PublicationId);
            Assert.Null(item.PreviousVersionId);
        });
    }

    private static Actor Creator() => new(Guid.NewGuid(), new HashSet<string> { Permissions.Create });
    [Fact]
    public async Task CloneHonorsSourceOwnershipRevisionAndCurrentGrant()
    {
        var store = new Store();
        var service = Service(store);
        var owner = Creator();
        var course = await service.CreateAsync(owner, "Travel", "A1", default);
        foreach (var (actor, revision, status, code) in new[]
        {
            (new Actor(owner.Id, new HashSet<string>()), course.Revision, 403, "access.denied"),
            (Creator(), course.Revision, 404, "content.not_found"),
            (owner, Guid.NewGuid(), 409, "content.stale_revision"),
            (owner, course.Revision, 409, "content.invalid_transition")
        })
        {
            var failure = await Assert.ThrowsAsync<UseCaseException>(() => service.CloneAsync(actor, course.Id, revision, default));
            Assert.Equal((status, code), (failure.Status, failure.Code));
        }
        Assert.Equal(1, store.Commits);
        Assert.Equal(course.Id, store.Course!.Id);
    }

    [Fact]
    public async Task CloneAllocatesVersionAfterExistingSiblingsAndCommitsOneDraft()
    {
        var store = new Store { LatestVersionNumber = 7 };
        var service = Service(store);
        var owner = Creator();
        var reviewer = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.Approve, Permissions.Publish });
        var course = await service.CreateAsync(owner, "Travel", "A1", default);
        course = await service.AddLessonAsync(owner, course.Id, course.Revision, "Hello", "Say hello", default);
        course = await service.SubmitAsync(owner, course.Id, course.Revision, default);
        course = await service.ApproveAsync(reviewer, course.Id, course.Revision, default);
        course = await service.PublishAsync(reviewer, course.Id, course.Revision, default);
        var source = store.Course!;
        var commits = store.Commits;

        var draft = await service.CloneAsync(owner, course.Id, course.Revision, default);

        Assert.Equal((course.CourseId, 8, (Guid?)course.Id, "Draft"),
            (draft.CourseId, draft.VersionNumber, draft.BasedOnVersionId, draft.Status));
        Assert.NotEqual(course.Lessons.Single().Id, draft.Lessons.Single().Id);
        Assert.Equal(PublicationStatus.Published, source.Status);
        Assert.Equal(course.Revision, source.Revision);
        Assert.Empty(store.Course!.ReviewRequests);
        Assert.Equal(commits + 1, store.Commits);
    }
    [Fact]
    public async Task RevokedReviewGrantInsideBoundaryCannotMutateOrAudit()
    {
        var store = new Store();
        var service = Service(store);
        var owner = Creator();
        var course = await service.CreateAsync(owner, "Travel", "A1", default);
        course = await service.AddLessonAsync(owner, course.Id, course.Revision, "Hello", "Say hello", default);
        course = await service.SubmitAsync(owner, course.Id, course.Revision, default);
        var reviewer = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.Approve });
        store.CurrentActor = new Actor(reviewer.Id, new HashSet<string> { Permissions.AdminAccess });
        var commits = store.Commits;
        var failure = await Assert.ThrowsAsync<UseCaseException>(() => service.ApproveAsync(reviewer, course.Id, course.Revision, default));
        Assert.Equal(403, failure.Status);
        Assert.Equal(commits, store.Commits);
        Assert.Empty(store.Reviews);
        Assert.Equal(PublicationStatus.InReview, store.Course!.Status);
    }

    private static CourseUseCases Service(Store store) => new(store, store, store, TimeProvider.System, store, store, store);
    private sealed class Store : ICourseRepository, ICourseQueries, IUnitOfWork, ICourseReviewAuditWriter, ICoursePublications, IPrivilegedContentTransaction
    {
        public CourseVersion? Course { get; private set; }
        public Dictionary<Guid, Guid> Links { get; } = [];
        public Task<Guid?> FindLinkedAccountAsync(Guid userId, CancellationToken ct) => Task.FromResult(Links.TryGetValue(userId, out var linked) ? (Guid?)linked : null);
        public int? LatestVersionNumber { get; init; } = 1;
        public int Commits { get; private set; }
        public CatalogFilter? LastFilter { get; private set; }
        public CatalogPage Page { get; } = new([], 0, 1, 30, 0);
        public CoursePreview? Preview { get; set; }
        public string? PreviewTopic { get; init; }
        public List<CourseReviewAudit> Reviews { get; } = [];
        public Actor? CurrentActor { get; set; }
        public Task<T> ExecuteAsync<T>(Actor actor, string permission, Func<Actor, Task<T>> operation, CancellationToken ct) =>
            operation(CurrentActor ?? actor);
        public PublicationWindow? Active { get; private set; }
        public void Add(CourseVersion version) => Course = version;
        public void Add(CourseReviewAudit audit) => Reviews.Add(audit);
        public void Add(PublicationWindow window) => Active = window;
        public Task<Guid?> FindCourseIdAsync(Guid versionId, CancellationToken ct) =>
            Task.FromResult(Course?.Id == versionId ? (Guid?)Course.CourseId : null);
        public Task<ActivePublication?> FindActiveAsync(Guid courseId, CancellationToken ct) =>
            Task.FromResult(Active?.CourseId == courseId && Course is not null ? new ActivePublication(Active, Course.Number) : null);
        public Task<T> InTransactionAsync<T>(Guid courseId, PublicationLock mode, Func<Task<T>> operation, CancellationToken ct)
        {
            Assert.Equal(PublicationLock.Exclusive, mode);
            return operation();
        }
        public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) => Task.FromResult(Course?.Id == id ? Course : null);
        public Task<int?> FindLatestOwnedVersionNumberAsync(Guid courseId, Guid authorId, CancellationToken ct) => Task.FromResult(LatestVersionNumber);
        public Task CommitAsync(CancellationToken ct)
        {
            Commits++;
            return Task.CompletedTask;
        }
        public Task CommitReorderAsync(Guid courseId, CancellationToken ct)
        {
            Commits++;
            return Task.CompletedTask;
        }
        public Task<CatalogPage> CatalogAsync(CatalogFilter filter, CancellationToken ct)
        {
            LastFilter = filter;
            return Task.FromResult(Page);
        }
        public Task<CoursePreview?> PreviewAsync(Guid id, string? topicSlug, CancellationToken ct) =>
            Task.FromResult(Preview?.Id == id && (topicSlug is null || topicSlug == PreviewTopic) ? Preview : null);
        public Task<IReadOnlyList<CourseDto>> OwnAsync(Guid authorId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<CourseDto>> PendingAsync(CancellationToken ct) => throw new NotSupportedException();
    }
}
