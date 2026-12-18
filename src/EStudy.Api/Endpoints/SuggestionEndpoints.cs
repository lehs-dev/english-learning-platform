using EStudy.Application.Learning.Knowledge;
using static V2Call;

internal static class SuggestionEndpoints
{
    private static object Project(StudyWindow window) =>
        new
        {
            date = window.Date,
            available = window.Available,
            items = window.Suggestions.Select(x => new
            {
                unitId = Str(x.Target.UnitId),
                x.Target.Label,
                x.Reason,
                lessonId = Str(x.Lesson.LessonId),
                x.Lesson.Title,
                x.Lesson.Mode,
                x.Lesson.Minutes,
            }),
        };

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "listStudyRecommendations", async c => new
        {
            today = Project(
                await c.Get<Suggestions>()
                    .ForAsync(c.Actor, c.Command.Today, c.Ct)
            ),
            tomorrow = Project(
                await c.Get<Suggestions>()
                    .ForAsync(c.Actor, c.Command.Today.AddDays(1), c.Ct)
            ),
        });
        V2Call.Map(api, "dismissStudyRecommendation", async c =>
        {
            await c.Get<Suggestions>()
                .SkipAsync(c.Actor, c.Command.Today, c.Id("unitId"), c.Ct);
            return new { saved = true };
        });
    }
}
