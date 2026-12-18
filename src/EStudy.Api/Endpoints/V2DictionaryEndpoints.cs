using EStudy.Application.Retention.Lexicon;
using EStudy.Domain.Retention.Lexicon;
using static V2Call;

internal static class V2DictionaryEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "searchDictionary", c => Find(c, null));
        V2Call.Map(api, "getAffixWords", c => Find(c, c.Id("affixId")));
        V2Call.Map(api, "listIrregularVerbs", async c =>
            c.Page(
                (await Search(c, null))
                    .Where(x =>
                        x.Entry.PastSimple != null
                        && x.Entry.PastParticiple != null
                    )
                    .DistinctBy(x => x.Entry.Id)
                    .Select(x => new
                    {
                        wordId = Str(x.Entry.Id),
                        infinitive = x.Entry.Headword,
                        pastSimple = Forms(x.Entry.PastSimple!),
                        pastParticiple = Forms(x.Entry.PastParticiple!),
                        x.Sense.MeaningVi,
                    })
            )
        );
        V2Call.Map(api, "listAffixes", async c =>
            c.Page(
                (await c.Get<IDictionaryQueries>().AffixesAsync(c.Ct))
                    .Where(a =>
                        (c.Query("kind") == null || a.Kind == c.Query("kind"))
                        && a.Form.Contains(
                            c.Query("q")?.Trim() ?? "",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    .Select(AffixRow)
            )
        );
        V2Call.Map(api, "listSounds", async c => new
        {
            items = (
                await c.Get<ILexiconStore>()
                    .SoundsAsync(c.Query("accent") ?? throw Invalid(), c.Ct)
            ).Select(s => new
            {
                soundId = Str(s.Id),
                s.Accent,
                s.Symbol,
                s.Category,
                row = s.GridRow,
                column = s.GridCol,
                s.GuideVi,
                audioId = Str(s.AudioId),
                exampleSenseId = Str(s.ExampleSenseId),
            }),
        });
        V2Call.Map(api, "getWord", async c =>
        {
            var store = c.Get<ILexiconStore>();
            var id = c.Id("wordId");
            var word = await store.EntryAsync(id, c.Ct);
            if (word?.State != "Live")
                throw Missing();
            var entries = await store.LookupAsync(word.Headword, c.Ct);
            var main = entries.Single(x => x.Id == id);
            var family =
                word.FamilyKey == null
                    ? []
                    : await c.Get<IDictionaryQueries>()
                        .WordsAsync(
                            "",
                            false,
                            null,
                            null,
                            null,
                            word.FamilyKey,
                            c.Ct
                        );
            var first = main.Senses.OrderBy(s => s.Cefr).First();
            return new
            {
                wordId = Str(id),
                word.Headword,
                displayLevel = Level(first.Cefr),
                partsOfSpeech = entries.Select(x => x.PartOfSpeech).Distinct(),
                shortMeaningVi = first.MeaningVi,
                word.IpaUk,
                word.IpaUs,
                first.ExplanationVi,
                audioUkId = Str(main.AudioUkId),
                audioUsId = Str(main.AudioUsId),
                forms = Forms(word.PastSimple ?? "")
                    .Select(form => new { label = "Past simple", form })
                    .Concat(
                        Forms(word.PastParticiple ?? "")
                            .Select(form => new
                            {
                                label = "Past participle",
                                form,
                            })
                    ),
                groups = entries
                    .GroupBy(x => x.PartOfSpeech)
                    .Select(g => new
                    {
                        partOfSpeech = g.Key,
                        senses = g.SelectMany(x =>
                            x.Senses.Select(s => SenseRow(x, s))
                        ),
                    }),
                family = family
                    .Where(x => x.Entry.Id != id)
                    .DistinctBy(x => x.Entry.Id)
                    .GroupBy(x => x.Entry.PartOfSpeech)
                    .Select(g => new
                    {
                        partOfSpeech = g.Key,
                        words = g.Select(x => new
                        {
                            wordId = Str(x.Entry.Id),
                            x.Entry.Headword,
                            x.Sense.MeaningVi,
                        }),
                    }),
                collocations = entries
                    .SelectMany(x => x.Usages)
                    .Where(u => u.Kind == "Collocation")
                    .Select(u => new
                    {
                        u.TextEn,
                        u.TextVi,
                        senseId = Str(u.SenseId),
                        wordId = Str(id),
                    }),
                affixes = main.Affixes.Select(AffixRow),
            };
        });
    }

    private static string[] Forms(string text) =>
        text.Split(
            [',', '/'],
            StringSplitOptions.TrimEntries
                | StringSplitOptions.RemoveEmptyEntries
        );

    private static object AffixRow(Affix a) =>
        new
        {
            affixId = Str(a.Id),
            a.Kind,
            a.Form,
            a.MeaningVi,
        };

    private static object SenseRow(DictionaryWord entry, WordSense s)
    {
        var uses = entry.Usages.Where(u => u.SenseId == s.Id);
        object Related(WordUsage u) =>
            new
            {
                wordId = (string?)null,
                headword = u.TextEn,
                meaningVi = u.TextVi,
            };
        return new
        {
            senseId = Str(s.Id),
            cefr = Level(s.Cefr),
            s.MeaningVi,
            s.DefinitionEn,
            s.ExplanationVi,
            examples = uses.Where(u => u.Kind == "Example")
                .Select(u => new { u.TextEn, u.TextVi }),
            synonyms = uses.Where(u => u.Kind == "Synonym").Select(Related),
            antonyms = uses.Where(u => u.Kind == "Antonym").Select(Related),
        };
    }

    private static Task<List<Lexeme>> Search(V2Call c, long? affix) =>
        c.Get<IDictionaryQueries>()
            .WordsAsync(
                c.Query("q")?.Trim() ?? "",
                c.Query("direction") == "ViEn",
                c.Query("cefr") is { } level ? Number(level) : null,
                c.Query("partOfSpeech"),
                affix,
                null,
                c.Ct
            );

    private static async Task<object?> Find(V2Call c, long? affix)
    {
        if (affix == null && string.IsNullOrWhiteSpace(c.Query("q")))
            throw Invalid();
        return c.Page(
            (await Search(c, affix))
                .GroupBy(x => x.Entry.Headword)
                .Select(g =>
                {
                    var best = g.MinBy(x => x.Sense.Cefr)!;
                    return new
                    {
                        wordId = Str(best.Entry.Id),
                        best.Entry.Headword,
                        displayLevel = Level(best.Sense.Cefr),
                        partsOfSpeech = g.Select(x => x.Entry.PartOfSpeech)
                            .Distinct(),
                        shortMeaningVi = best.Sense.MeaningVi,
                        best.Entry.IpaUk,
                        best.Entry.IpaUs,
                    };
                })
        );
    }
}
