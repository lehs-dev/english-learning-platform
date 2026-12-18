using EStudy.Application.Learning.Knowledge;
using static V2Call;

internal static class KnowledgeEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "listKnowledgeSources", async c =>
            c.Page(
                (
                    await c.Get<IKnowledgeStore>()
                        .SourcesAsync(
                            c.Query("q") ?? "",
                            c.Query("kind") ?? "Sense",
                            c.Ct
                        )
                ).Select(x => new
                {
                    sourceId = Str(x.Id),
                    x.Kind,
                    x.Label,
                })
            )
        );
        V2Call.Map(api, "getPlanAssessment", async c =>
        {
            var result = await c.Get<AssessmentService>()
                .SummaryAsync(c.Actor, c.Ct);
            var stats = result?.Stats ?? new CheckStats(0, 0, 0, 0, 0, 0, 0);
            return new
            {
                finished = result != null,
                enough = result?.Enough ?? false,
                stats,
                items = (result?.Papers ?? []).Select(x => new
                {
                    lessonId = Str(x.LessonId),
                    versionId = Str(x.VersionId),
                    x.Title,
                    x.Mode,
                    x.Minutes,
                }),
            };
        });
        V2Call.Map(api, "getMyKnowledgeDetail", async c =>
        {
            var unit = c.Id("unitId");
            var entries = await c.Get<IEvidenceStore>()
                .DetailsAsync(c.Actor, unit, c.Ct);
            var choices =
                entries.Count == 0
                    ? new List<PracticeOption>()
                    : await c.Get<Suggestions>()
                        .RelatedAsync(c.Actor, unit, c.Ct);
            return new
            {
                items = entries,
                lessons = choices.Select(x => new
                {
                    lessonId = Str(x.LessonId),
                    x.Title,
                    x.Mode,
                    x.Minutes,
                }),
            };
        });
        V2Call.Map(api, "getMyKnowledge", async c =>
        {
            var store = c.Get<IEvidenceStore>();
            var test = await store.OpenTestAsync(c.Actor, c.Ct);
            var records =
                test == null ? await store.SummariesAsync(c.Actor, c.Ct) : [];
            return new
            {
                testId = Str(test),
                today = c.Command.Today,
                items = records.Select(x => new
                {
                    unitId = Str(x.UnitId),
                    x.Label,
                    x.Skill,
                    x.Stage,
                    x.Correct,
                    x.Misses,
                    x.DistinctDays,
                    x.NextReview,
                    x.LastSeen,
                    x.LastOutcome,
                }),
            };
        });
        V2Call.Map(api, "listKnowledgeUnits", async c => new
        {
            items = (await c.Get<IKnowledgeStore>().UnitsAsync(c.Ct)).Select(
                u => new
                {
                    unitId = Str(u.Id),
                    u.Label,
                    u.Kind,
                    prerequisiteId = Str(u.PrerequisiteId),
                    u.Lessons,
                    u.Assessable,
                }
            ),
        });
        V2Call.Map(api, "createKnowledgeUnit", async c => new
        {
            unitId = Str(
                await c.Get<KnowledgeEditor>()
                    .CreateAsync(
                        c.Actor,
                        c.Text("label"),
                        c.Text("kind"),
                        c.Ref("sourceId"),
                        c.Ref("prerequisiteId"),
                        c.Ct
                    )
            ),
        });
        V2Call.Map(api, "getDraftKnowledge", async c => new
        {
            items = (
                await c.Get<KnowledgeEditor>()
                    .ReadAsync(c.Id("lessonId"), c.Id("versionId"), c.Ct)
            ).Select(k => new
            {
                unitId = Str(k.UnitId),
                k.Position,
                k.Mode,
                k.Relation,
                k.ErrorPattern,
            }),
        });
        V2Call.Map(api, "setDraftKnowledge", async c => new
        {
            stamp = await c.Get<KnowledgeEditor>()
                .BindAsync(
                    c.Actor,
                    c.Id("lessonId"),
                    c.Id("versionId"),
                    c.Stamp,
                    new(
                        0,
                        c.Int("position")!.Value,
                        Parse(c.Text("unitId")),
                        c.Text("mode"),
                        c.Text("relation"),
                        c.Optional("errorPattern")
                    ),
                    c.Ct
                ),
        });
    }
}
