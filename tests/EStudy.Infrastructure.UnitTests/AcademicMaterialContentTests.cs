using EStudy.Infrastructure.AcademicDemo;

namespace EStudy.Infrastructure.UnitTests;

public sealed class AcademicMaterialContentTests
{
    [Fact]
    public void RepublishingExistingLessonsPreservesModesAnswersAndCompletionKeys()
    {
        var original = new AcademicCatalog();
        var materials = new AcademicMaterialCatalog();
        Assert.Equal(original.Activities.Where(activity => activity.Module != "Vocabulary")
            .Select(activity => activity.Id).Distinct().Order(), materials.Lessons.Keys.Order());

        foreach (var lesson in materials.Lessons.Values)
        {
            var edited = lesson with { Data = AcademicMaterialContent.Normalize(lesson.Module, lesson.Data) };
            AcademicMaterialContent.RequirePublishable(edited, materials);
            var revised = AcademicMaterialContent.Activities(edited, version: 2).ToDictionary(activity => activity.Mode);
            var previous = original.LessonActivities(lesson.Id).ToArray();
            Assert.Equal(previous.Select(activity => activity.Mode).Order(), revised.Keys.Order());
            foreach (var before in previous)
            {
                var after = revised[before.Mode];
                Assert.Equal(before.CompletionKey, after.CompletionKey);
                Assert.Equal(before.Items.Select(item => (item.Type, item.Correct, item.Cue)),
                    after.Items.Select(item => (item.Type, item.Correct, item.Cue)));
                Assert.Equal(before.Items.SelectMany(item => item.Accepted ?? []),
                    after.Items.SelectMany(item => item.Accepted ?? []));
            }
        }
    }
}
