using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.UnitTests;

public sealed class CourseCloneTests
{
    [Fact]
    public void ClonePreservesOrderedSnapshotWithFreshPhysicalIdsAndRequiresReview()
    {
        var source = Published();
        var map = Map(source);
        var revision = Guid.NewGuid();

        var draft = source.CloneAsDraft(2, revision, map);

        Assert.Equal(map[source.Id], draft.Id);
        Assert.Equal(source.CourseId, draft.CourseId);
        Assert.Null(source.BasedOnVersionId);
        Assert.Equal(source.Id, draft.BasedOnVersionId);
        Assert.Equal(source.AuthorId, draft.AuthorId);
        Assert.Equal(2, draft.Number);
        Assert.Equal(revision, draft.Revision);
        Assert.Equal(PublicationStatus.Draft, draft.Status);
        Assert.Null(draft.ReviewerId);
        Assert.Null(draft.ReviewNote);
        Assert.Null(draft.PublishedAt);
        Assert.Empty(draft.ReviewRequests);
        Assert.Equal("Tiếng Việt", source.Title);
        Assert.Equal("Summary", source.Summary);
        Assert.Equal("Objective", source.Objective);
        Assert.Equal(source.Title, draft.Title);
        Assert.Equal(source.Level, draft.Level);
        Assert.Equal(source.Summary, draft.Summary);
        Assert.Equal(source.Objective, draft.Objective);
        Assert.Equal(source.Topics.Select(t => t.Id), draft.Topics.Select(t => t.Id));

        var expectedSections = source.Sections.OrderBy(s => s.Position).ToArray();
        Assert.Equal(expectedSections.Select(s => map[s.Id]), draft.Sections.Select(s => s.Id));
        for (var i = 0; i < expectedSections.Length; i++)
        {
            var original = expectedSections[i];
            var copy = draft.Sections[i];
            Assert.NotSame(original, copy);
            Assert.Equal(original.Id, original.LogicalId);
            Assert.Equal((original.Title, original.Objective, original.Position, original.IsDefault, original.LogicalId),
                (copy.Title, copy.Objective, copy.Position, copy.IsDefault, copy.LogicalId));
            var expectedLessons = original.Lessons.OrderBy(l => l.Position).ToArray();
            Assert.Equal(expectedLessons.Select(l => map[l.Id]), copy.Lessons.Select(l => l.Id));
            for (var j = 0; j < expectedLessons.Length; j++)
            {
                var lesson = expectedLessons[j];
                var clonedLesson = copy.Lessons[j];
                Assert.NotSame(lesson, clonedLesson);
                Assert.Equal(lesson.Id, lesson.LogicalId);
                Assert.Equal(lesson.LogicalId, clonedLesson.LogicalId);
                Assert.Equal(copy.Id, clonedLesson.SectionId);
                Assert.Same(clonedLesson, draft.Lessons.Single(l => l.Id == clonedLesson.Id));
                Assert.Equal((lesson.Title, lesson.Position, lesson.InstructionText),
                    (clonedLesson.Title, clonedLesson.Position, clonedLesson.InstructionText));
                var blocks = lesson.Blocks.OrderBy(b => b.Position).ToArray();
                Assert.Equal(blocks.Select(b => map[b.Id]), clonedLesson.Blocks.Select(b => b.Id));
                for (var k = 0; k < blocks.Length; k++)
                {
                    var block = blocks[k];
                    var clonedBlock = clonedLesson.Blocks[k];
                    Assert.NotSame(block, clonedBlock);
                    Assert.Equal(clonedLesson.Id, clonedBlock.LessonId);
                    Assert.Equal((block.Type, block.Position, block.Payload, block.SchemaVersion, block.RequiresAcknowledgment),
                        (clonedBlock.Type, clonedBlock.Position, clonedBlock.Payload, clonedBlock.SchemaVersion, clonedBlock.RequiresAcknowledgment));
                    if (block.Exercise is { } exercise)
                    {
                        var clonedExercise = Assert.IsType<Exercise>(clonedBlock.Exercise);
                        Assert.NotSame(exercise, clonedExercise);
                        Assert.Equal(map[exercise.Id], clonedExercise.Id);
                        Assert.Equal(clonedBlock.Id, clonedExercise.BlockId);
                        Assert.Equal((exercise.EvaluatorVersion, exercise.AnswerJson, exercise.Feedback, exercise.Required, exercise.MaxPoints, exercise.Hint),
                            (clonedExercise.EvaluatorVersion, clonedExercise.AnswerJson, clonedExercise.Feedback, clonedExercise.Required,
                                clonedExercise.MaxPoints, clonedExercise.Hint));
                    }
                    else
                        Assert.Null(clonedBlock.Exercise);
                }
            }
        }

        var sourceRevision = source.Revision;
        var sourceLesson = source.DefaultSection!.Lessons[0];
        draft.EditLesson(map[sourceLesson.Id], "Changed", "New instruction", Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal("Xin chào", sourceLesson.Title);
        Assert.Equal("Chào bạn", sourceLesson.InstructionText);
        Assert.Equal(sourceRevision, source.Revision);
        Assert.Equal(PublicationStatus.Published, source.Status);
        Assert.Equal(DateTimeOffset.UnixEpoch, source.PublishedAt);
        Assert.Throws<DomainException>(() => draft.Publish(Guid.NewGuid(), DateTimeOffset.UnixEpoch, Guid.NewGuid()));
        Publish(draft);
        Assert.Equal(PublicationStatus.Published, draft.Status);
        var sourceReview = Assert.Single(source.ReviewRequests);
        var draftReview = Assert.Single(draft.ReviewRequests);
        Assert.NotEqual(sourceReview.Id, draftReview.Id);
        Assert.Equal(draft.Id, draftReview.CourseVersionId);
        Assert.Equal(1, draftReview.Round);
    }

    [Fact]
    public void MultipleClonesPreserveLogicalIdsAndReserveFreshPhysicalIds()
    {
        var first = Published();
        var second = first.CloneAsDraft(2, Guid.NewGuid(), Map(first));
        Assert.Equal("content.invalid_section", Assert.Throws<DomainException>(
            () => second.AddSection(first.Sections[0].Id, "Duplicate identity", null, Guid.NewGuid())).Code);
        Assert.Equal("content.invalid_lesson", Assert.Throws<DomainException>(
            () => second.AddLesson(first.Lessons[0].Id, "Duplicate identity", "Text", Guid.NewGuid(), second.Sections[0].Id,
                Guid.NewGuid(), Guid.NewGuid())).Code);
        Publish(second);

        var reusedLogicalId = Map(second);
        reusedLogicalId[second.Id] = first.Sections[0].Id;
        Assert.Equal("content.invalid_id", Assert.Throws<DomainException>(
            () => second.CloneAsDraft(3, Guid.NewGuid(), reusedLogicalId)).Code);

        var third = second.CloneAsDraft(3, Guid.NewGuid(), Map(second));
        Assert.Equal(second.Id, third.BasedOnVersionId);
        Assert.Equal(first.Sections.OrderBy(s => s.Position).Select(s => s.LogicalId), third.Sections.Select(s => s.LogicalId));
        Assert.Equal(second.Lessons.Select(l => l.LogicalId), third.Lessons.Select(l => l.LogicalId));
        Assert.Empty(first.Sections.Select(s => s.Id).Intersect(third.Sections.Select(s => s.Id)));
        Assert.Empty(first.Lessons.Select(l => l.Id).Intersect(third.Lessons.Select(l => l.Id)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CloneRejectsUnknownImportedLogicalIdentity(bool sectionIsMissing)
    {
        var first = Published();
        var imported = first.CloneAsDraft(2, Guid.NewGuid(), Map(first));
        Publish(imported);
        // Simulate materializing an older row with an unknown logical identity.
        object row = sectionIsMissing ? imported.Sections[0] : imported.Lessons[0];
        row.GetType().GetProperty(nameof(Section.LogicalId))!.SetValue(row, null);
        var revision = imported.Revision;

        var error = Assert.Throws<DomainException>(() => imported.CloneAsDraft(3, Guid.NewGuid(), Map(imported)));

        Assert.Equal("content.logical_identity_required", error.Code);
        Assert.Null(row.GetType().GetProperty(nameof(Section.LogicalId))!.GetValue(row));
        Assert.Equal(PublicationStatus.Published, imported.Status);
        Assert.Equal(revision, imported.Revision);
    }

    [Fact]
    public void CloneRejectsNonPublishedSource()
    {
        var source = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid());
        Assert.Equal("content.invalid_transition", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), Map(source))).Code);
        Assert.Equal(PublicationStatus.Draft, source.Status);
    }

    [Fact]
    public void CloneRejectsInvalidNumberRevisionAndPhysicalIdMapWithoutChangingSource()
    {
        var source = Published();
        var revision = source.Revision;
        var map = Map(source);
        Assert.Equal("content.invalid_version", Assert.Throws<DomainException>(() => source.CloneAsDraft(1, Guid.NewGuid(), map)).Code);
        Assert.Equal("content.invalid_revision", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, revision, map)).Code);
        var missing = new Dictionary<Guid, Guid>(map);
        missing.Remove(source.Id);
        Assert.Equal("content.invalid_id", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), missing)).Code);
        var reused = new Dictionary<Guid, Guid>(map) { [source.Id] = source.Id };
        Assert.Equal("content.invalid_id", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), reused)).Code);
        var duplicate = new Dictionary<Guid, Guid>(map) { [source.Id] = map[source.Sections[0].Id] };
        Assert.Equal("content.invalid_id", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), duplicate)).Code);
        var empty = new Dictionary<Guid, Guid>(map) { [source.Id] = Guid.Empty };
        Assert.Equal("content.invalid_id", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), empty)).Code);
        Assert.Equal(revision, source.Revision);
        Assert.Equal(PublicationStatus.Published, source.Status);
        Assert.Equal(1, source.Number);
        Assert.Equal(3, source.Sections.Count);
    }

    private static Dictionary<Guid, Guid> Map(CourseVersion source)
    {
        var ids = new Dictionary<Guid, Guid> { [source.Id] = Guid.NewGuid() };
        foreach (var section in source.Sections)
        {
            ids.Add(section.Id, Guid.NewGuid());
            foreach (var lesson in section.Lessons)
            {
                ids.Add(lesson.Id, Guid.NewGuid());
                foreach (var block in lesson.Blocks)
                {
                    ids.Add(block.Id, Guid.NewGuid());
                    if (block.Exercise is { } exercise)
                        ids.Add(exercise.Id, Guid.NewGuid());
                }
            }
        }
        return ids;
    }

    private static CourseVersion Published()
    {
        var course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " Tiếng Việt ", ProficiencyLevel.A2,
            Guid.NewGuid(), " Summary ", " Objective ", [Topic.FromSlug("speaking"), Topic.FromSlug("travel")]);
        var first = Guid.NewGuid();
        var defaultSection = Guid.NewGuid();
        course.AddLesson(first, "Xin chào", "Chào bạn", Guid.NewGuid(), null, defaultSection, Guid.NewGuid());
        course.RenameSection(defaultSection, "Mở đầu", "Greetings", Guid.NewGuid());
        var secondSection = Guid.NewGuid();
        var emptySection = Guid.NewGuid();
        course.AddSection(secondSection, "Practice", "Practice goal", Guid.NewGuid());
        course.AddSection(emptySection, "Empty", null, Guid.NewGuid());
        var second = Guid.NewGuid();
        var third = Guid.NewGuid();
        course.AddLesson(second, "Two", "Second", Guid.NewGuid(), secondSection, Guid.NewGuid(), Guid.NewGuid());
        course.AddLesson(third, "Three", "Third", Guid.NewGuid(), secondSection, Guid.NewGuid(), Guid.NewGuid());
        course.ReorderLessons(secondSection, [third, second], Guid.NewGuid());
        course.ReorderSections([secondSection, emptySection, defaultSection], Guid.NewGuid());
        course.AddExercise(first, ExerciseType.Mcq,
            """{"prompt":"What is 2 + 2?","options":[{"id":"a","text":"3"},{"id":"b","text":"4"}]}""",
            """{"correctOptionIds":["b"]}""", "Correct", 5, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " Try adding two more. ");
        course.AddInstructionBlock(first, "More practice", Guid.NewGuid(), Guid.NewGuid(), requiresAcknowledgment: true);
        course.AddExercise(first, ExerciseType.Typing,
            """{"prompt":"Type Xin chào"}""", """{"expected":"Xin chào"}""", null, 2, false,
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Publish(course);
        return course;
    }

    private static void Publish(CourseVersion course)
    {
        var requestId = Guid.NewGuid();
        course.SubmitForReview(Guid.NewGuid(), requestId, DateTimeOffset.UnixEpoch);
        course.Approve(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch, requestId);
        course.Publish(Guid.NewGuid(), DateTimeOffset.UnixEpoch, Guid.NewGuid(), requestId);
    }
}
