using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;

namespace EStudy.Domain.UnitTests;

public sealed class CurriculumTests
{
    private static readonly DateTimeOffset PublishedAt = new(2026, 12, 4, 8, 0, 0, TimeSpan.FromHours(7));

    [Fact]
    public void PublishedCompositionPinsTypedResourcesAndChapterOrder()
    {
        var version = Draft(Guid.NewGuid(), 1);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var grammar = CurriculumResource.GrammarLesson(Guid.NewGuid(), Guid.NewGuid());
        var vocabulary = CurriculumResource.VocabularyGroup(Guid.NewGuid(), Guid.NewGuid());
        version.AddChapter(first, first, " Bắt đầu ");
        version.AddChapter(second, second, "Ôn lại");
        version.AddItem(first, Guid.NewGuid(), Guid.NewGuid(), grammar);
        version.AddItem(first, Guid.NewGuid(), Guid.NewGuid(), vocabulary);
        version.AddItem(second, Guid.NewGuid(), Guid.NewGuid(), grammar);

        version.Publish(PublishedAt);

        Assert.Equal(TimeSpan.Zero, version.PublishedAt!.Value.Offset);
        Assert.Equal([1, 2], version.Chapters.Select(chapter => chapter.Position));
        Assert.Equal("Bắt đầu", version.Chapters[0].Title);
        Assert.Equal([grammar, vocabulary], version.Chapters[0].Items.Select(item => item.Resource));
        Assert.Equal(grammar, Assert.Single(version.Chapters[1].Items).Resource);
        Assert.Null(grammar.VocabularyGroupId);
        Assert.Null(vocabulary.CourseVersionId);
        Assert.Equal("curriculum.version_published", Assert.Throws<DomainException>(() =>
            version.AddItem(first, Guid.NewGuid(), Guid.NewGuid(), grammar)).Code);
        Assert.Equal("curriculum.version_published", Assert.Throws<DomainException>(() =>
            version.AddChapter(Guid.NewGuid(), Guid.NewGuid(), "New")).Code);
    }

    [Fact]
    public void RejectsEmptyChaptersAndDuplicateLogicalItemsAcrossChapters()
    {
        var version = Draft(Guid.NewGuid(), 1);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var logicalItem = Guid.NewGuid();
        var resource = CurriculumResource.SentenceLesson(Guid.NewGuid(), Guid.NewGuid());
        version.AddChapter(first, first, "First");
        version.AddChapter(second, second, "Second");
        version.AddItem(first, Guid.NewGuid(), logicalItem, resource);

        Assert.Equal("curriculum.invalid_item", Assert.Throws<DomainException>(() =>
            version.AddItem(second, Guid.NewGuid(), logicalItem, resource)).Code);
        Assert.Equal("curriculum.empty_chapter", Assert.Throws<DomainException>(() => version.Publish(PublishedAt)).Code);
        Assert.Null(version.PublishedAt);
        Assert.Empty(version.Chapters[1].Items);
    }

    [Fact]
    public void ExplicitVersionSwitchPreservesPriorPinAndSameVersionReplays()
    {
        var pathId = Guid.NewGuid();
        var original = Published(pathId, 1);
        var newer = Published(pathId, 2);
        var learner = Guid.NewGuid();
        var selection = LearnerPathSelection.Select(Guid.NewGuid(), learner, original, PublishedAt);
        var switchAt = PublishedAt.AddMinutes(1);

        Assert.Same(selection, selection.SwitchTo(Guid.NewGuid(), original, switchAt));
        Assert.Null(selection.EndedAt);
        var next = selection.SwitchTo(Guid.NewGuid(), newer, switchAt);

        Assert.Equal(original.Id, selection.CurriculumVersionId);
        Assert.Equal(selection.EndedAt, next.SelectedAt);
        Assert.Equal(newer.Id, next.CurriculumVersionId);
        Assert.Equal(learner, next.LearnerId);
        Assert.Null(next.EndedAt);
        Assert.Equal("curriculum.selection_changed", Assert.Throws<DomainException>(() =>
            selection.SwitchTo(Guid.NewGuid(), newer, switchAt)).Code);
    }

    [Fact]
    public void UnavailableTargetLeavesSelectionOpen()
    {
        var original = Published(Guid.NewGuid(), 1);
        var draft = Draft(Guid.NewGuid(), 1);
        var selection = LearnerPathSelection.Select(Guid.NewGuid(), Guid.NewGuid(), original, PublishedAt);

        Assert.Equal("curriculum.version_unavailable", Assert.Throws<DomainException>(() =>
            selection.SwitchTo(Guid.NewGuid(), draft, PublishedAt.AddMinutes(10))).Code);
        Assert.Null(selection.EndedAt);
        Assert.Equal(original.Id, selection.CurriculumVersionId);
        Assert.Equal("curriculum.invalid_resource", Assert.Throws<DomainException>(() =>
            CurriculumResource.VocabularyGroup(Guid.Empty, Guid.NewGuid())).Code);
    }

    private static CurriculumVersion Draft(Guid pathId, int number) =>
        CurriculumVersion.CreateDraft(Guid.NewGuid(), pathId, number, "Đi lại và hội thoại", ProficiencyLevel.A1);

    private static CurriculumVersion Published(Guid pathId, int number)
    {
        var version = Draft(pathId, number);
        var chapterId = Guid.NewGuid();
        version.AddChapter(chapterId, chapterId, "Chào hỏi");
        version.AddItem(chapterId, Guid.NewGuid(), Guid.NewGuid(), CurriculumResource.SentenceLesson(Guid.NewGuid(), Guid.NewGuid()));
        version.Publish(PublishedAt);
        return version;
    }
}
