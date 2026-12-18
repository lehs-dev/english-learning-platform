using EStudy.Application.Common;
using EStudy.Application.Retention.Cards;
using EStudy.Domain.Retention;
using static V2Call;

internal static class V2FlashcardEndpoints
{
    private static Task<List<SavedCard>> Cards(V2Call c) =>
        c.Get<IFlashcardQueries>().SavedAsync(c.Actor, c.Ct);

    private static object Row(SavedCard x) =>
        new
        {
            cardId = Str(x.Id),
            deckId = Str(x.DeckId),
            wordId = Str(x.WordId),
            x.English,
            x.Vietnamese,
            x.Stage,
            dueAt = Utc(x.DueAt),
            x.IsPaused,
            x.IsLastCopy,
            x.Stamp,
        };

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "listDecks", async c =>
        {
            var cards = (await Cards(c)).ToLookup(s => s.DeckId);
            return c.Page(
                (await c.Get<CardService>().DecksAsync(c.Actor, c.Ct)).Select(
                    x => new
                    {
                        deckId = Str(x.Id),
                        x.Title,
                        cardCount = cards[x.Id].Count(),
                        dueCount = cards[x.Id]
                            .Count(r =>
                                !r.IsPaused && r.DueAt <= c.Command.Utc
                            ),
                    }
                )
            );
        });
        V2Call.Map(api, "createDeck", async c =>
        {
            var d = await c.Get<CardService>()
                .CreateDeckAsync(c.Actor, c.Text("title"), c.Ct);
            c.Status = 201;
            return new
            {
                deckId = Str(d.Id),
                d.Title,
                cardCount = 0,
                dueCount = 0,
            };
        });
        V2Call.Map(api, "listCards", async c =>
            c.Page(
                (await Cards(c))
                    .Where(x =>
                        (
                            c.Query("deckId") == null
                            || Str(x.DeckId) == c.Query("deckId")
                        )
                        && (
                            c.Query("dueOnly") != "true"
                            || !x.IsPaused && x.DueAt <= c.Command.Utc
                        )
                    )
                    .DistinctBy(x => x.Id)
                    .Select(Row)
            )
        );
        V2Call.Map(api, "saveCard", async c =>
        {
            var deck = c.Id("deckId");
            var service = c.Get<CardService>();
            var word = c.Ref("wordId");
            var existing = word.HasValue
                ? (await Cards(c)).SingleOrDefault(x =>
                    x.WordId == word && x.DeckId == deck
                )
                : null;
            if (existing != null)
                return Row(existing);
            var card = word is long id
                ? await service.AddSenseAsync(
                    c.Actor,
                    deck,
                    await c.Get<IFlashcardQueries>().FirstSenseAsync(id, c.Ct)
                        ?? throw Missing(),
                    c.Ct
                )
                : await service.AddCustomAsync(
                    c.Actor,
                    deck,
                    c.Text("english"),
                    c.Text("vietnamese"),
                    c.Ct
                );
            c.Status = 201;
            return Row(
                (await Cards(c)).Single(x =>
                    x.Id == card.Id && x.DeckId == deck
                )
            );
        });
        V2Call.Map(api, "pauseCard", async c =>
        {
            var id = c.Id("cardId");
            if (!(await Cards(c)).Any(x => x.Id == id))
                throw Missing();
            await c.Get<CardService>()
                .SetPausedAsync(
                    c.Actor,
                    id,
                    c.Flag("isPaused")!.Value,
                    c.Stamp,
                    c.Ct
                );
            return Row((await Cards(c)).First(x => x.Id == id));
        });
        V2Call.Map(api, "removeCard", async c =>
        {
            var id = c.Id("cardId");
            var deck = c.Id("deckId");
            var row = (await Cards(c)).SingleOrDefault(x =>
                x.Id == id && x.DeckId == deck
            ) ?? throw Missing();
            c.RequireMatch(row.Stamp);
            if (row.IsLastCopy && c.Query("confirmLastCard") != "true")
                throw new UseCaseException(
                    409,
                    "deck.last_card_confirmation_required",
                    "Confirm removal of the last copy."
                );
            await c.Get<CardService>()
                .SetMembershipAsync(c.Actor, deck, id, false, c.Ct);
            c.Status = 204;
            return null;
        });
        V2Call.Map(api, "reviewCard", async c =>
        {
            var id = c.Id("cardId");
            if (!(await Cards(c)).Any(x => x.Id == id))
                throw Missing();
            var result = await c.Get<CardService>()
                .ReviewAsync(
                    c.Actor,
                    id,
                    c.Key,
                    Enum.Parse<RecallRating>(c.Text("rating")),
                    c.Stamp,
                    c.Ct
                );
            var row = (await Cards(c)).First(x => x.Id == id);
            var entries = await V2PlanningEndpoints.History(c, c.Command.Today);
            return new
            {
                reviewId = Str(result.Review.Id),
                card = Row(row),
                xpAwarded = result.Points,
                grants = entries
                    .Where(x => x.ReviewId == result.Review.Id)
                    .Select(V2PlanningEndpoints.Entry),
            };
        });
    }
}
