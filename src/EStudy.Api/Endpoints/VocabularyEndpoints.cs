using EStudy.Application.Retention;

internal static class VocabularyEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var vocabulary = api.MapGroup("/vocabulary")
            .RequireAuthorization()
            .NoStore();

        vocabulary.MapGet(
            "/entries",
            async (
                string? q,
                int? page,
                CurrentAccount account,
                VocabularyService useCases,
                CancellationToken ct
            ) =>
                await useCases.EntriesAsync(
                    await account.RequireAsync(ct),
                    q,
                    page ?? 1,
                    ct
                )
        );

        vocabulary.MapGet(
            "/entries/{entryId:guid}",
            async (
                Guid entryId,
                CurrentAccount account,
                VocabularyService useCases,
                CancellationToken ct
            ) =>
                await useCases.EntryAsync(
                    await account.RequireAsync(ct),
                    entryId,
                    ct
                )
        );

        vocabulary.MapGet(
            "",
            async (
                int? page,
                CurrentAccount account,
                VocabularyService useCases,
                CancellationToken ct
            ) =>
                await useCases.BankAsync(
                    await account.RequireAsync(ct),
                    page ?? 1,
                    ct
                )
        );

        vocabulary.MapPost(
            "/{entryId:guid}/add",
            async (
                Guid entryId,
                VocabularyAddInput input,
                CurrentAccount account,
                VocabularyService useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.AddAsync(
                        await account.RequireAsync(ct),
                        entryId,
                        input,
                        ct
                    )
                )
        );

        vocabulary.MapGet(
            "/due",
            async (
                int? page,
                int? pageSize,
                CurrentAccount account,
                VocabularyReviewService useCases,
                CancellationToken ct
            ) =>
                await useCases.DueAsync(
                    await account.RequireAsync(ct),
                    page ?? 1,
                    pageSize ?? 20,
                    ct
                )
        );

        vocabulary.MapPost(
            "/{id:guid}/review",
            async (
                Guid id,
                ReviewInput input,
                CurrentAccount account,
                VocabularyReviewService useCases,
                CancellationToken ct
            ) =>
                Results.Ok(
                    await useCases.ReviewAsync(
                        await account.RequireAsync(ct),
                        id,
                        input,
                        ct
                    )
                )
        );

        var vocabularyCollections = vocabulary.MapGroup("/collections");

        vocabularyCollections.MapGet(
            "",
            async (
                string? level,
                string? topic,
                string? q,
                int? page,
                CurrentAccount account,
                VocabularyCollectionService useCases,
                CancellationToken ct
            ) =>
                await useCases.ListAsync(
                    await account.RequireAsync(ct),
                    level,
                    topic,
                    q,
                    page ?? 1,
                    ct
                )
        );

        vocabularyCollections.MapGet(
            "/{slug}",
            async (
                string slug,
                CurrentAccount account,
                VocabularyCollectionService useCases,
                CancellationToken ct
            ) =>
                await useCases.DetailAsync(
                    await account.RequireAsync(ct),
                    slug,
                    ct
                )
        );

        vocabularyCollections.MapGet(
            "/{slug}/groups/{groupId:guid}",
            async (
                string slug,
                Guid groupId,
                int? page,
                CurrentAccount account,
                VocabularyCollectionService useCases,
                CancellationToken ct
            ) =>
                await useCases.GroupAsync(
                    await account.RequireAsync(ct),
                    slug,
                    groupId,
                    page ?? 1,
                    ct
                )
        );

        var dictionary = api.MapGroup("/dictionary")
            .RequireAuthorization()
            .NoStore();

        dictionary.MapGet(
            "",
            async (
                string? q,
                int? limit,
                CurrentAccount account,
                DictionaryService useCases,
                CancellationToken ct
            ) =>
                await useCases.SearchAsync(
                    await account.RequireAsync(ct),
                    q,
                    limit ?? 20,
                    ct
                )
        );

        dictionary.MapGet(
            "/{id:guid}",
            async (
                Guid id,
                CurrentAccount account,
                DictionaryService useCases,
                CancellationToken ct
            ) =>
                await useCases.DetailAsync(
                    await account.RequireAsync(ct),
                    id,
                    ct
                )
        );
    }
}
