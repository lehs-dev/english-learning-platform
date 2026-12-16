using System.Text.Json;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Core.Tests.Shared;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.SelfStudy;

internal static class VocabularyLibraryCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Vocabulary-library characterization",
            (
                "Bank selection retains aliases, multiple levels and normalized topics",
                BankSelection
            ),
            (
                "Nearby words use bounded edit distance and deterministic ordering",
                NearbyWords
            ),
            (
                "Pagination retains total, bank total and filtered counts",
                Pagination
            ),
            (
                "Suggestions respect language and explicit bank selection",
                SearchSuggestions
            ),
            (
                "Practice choices exclude every own meaning and preserve stable order",
                PracticeQuestions
            )
        );

    private static VocabularyWord Word(
        string id,
        string english,
        string meaning,
        string? level = "A1"
    ) =>
        new(
            id,
            english,
            meaning,
            null,
            null,
            "noun",
            null,
            null,
            null,
            level,
            null,
            null,
            null,
            null,
            false,
            false
        );

    private static Task BankSelection() =>
        Sync(() =>
        {
            var beginner = Word("first", "station", "nhà ga") with
            {
                Topic = "Đi lại",
            };
            var advanced = Word("second", "bank", "ngân hàng", "C1") with
            {
                Levels = ["A2", "C1"],
            };
            var proficient = Word("third", "nuance", "sắc thái", "C2");
            VocabularyWord[] words = [beginner, advanced, proficient];
            Equal(
                "first,second",
                string.Join(
                    ',',
                    VocabularyCatalogPolicy
                        .InBank(words, "cot-loi")
                        .Select(word => word.Id)
                )
            );
            Equal(
                "first,second",
                string.Join(
                    ',',
                    VocabularyCatalogPolicy
                        .InBank(words, "oxford-3000")
                        .Select(word => word.Id)
                )
            );
            Equal(
                "second",
                string.Join(
                    ',',
                    VocabularyCatalogPolicy
                        .InBank(words, "nang-cao")
                        .Select(word => word.Id)
                )
            );
            Equal(
                "second,third",
                string.Join(
                    ',',
                    VocabularyCatalogPolicy
                        .InBank(words, "oxford-5000")
                        .Select(word => word.Id)
                )
            );
            Equal(
                "second",
                VocabularyCatalogPolicy.InBank(words, "ielts-a2").Single().Id
            );
            Equal(
                "first",
                VocabularyCatalogPolicy
                    .InBank(words, "chu-de-di-lai")
                    .Single()
                    .Id
            );
            Equal(0, VocabularyCatalogPolicy.InBank(words, "unknown").Count());
            Equal(3, VocabularyCatalogPolicy.InBank(words, "").Count());
            Equal(false, VocabularyCatalogPolicy.HasLevel(beginner, "a1"));
        });

    private static Task NearbyWords() =>
        Sync(() =>
        {
            VocabularyWord[] words =
            [
                Word("cat", "cat", "mèo"),
                Word("cart", "cart", "xe đẩy"),
                Word("cats", "cats", "những con mèo"),
                Word("cattle", "cattle", "gia súc"),
                Word("dog", "dog", "chó"),
            ];
            Equal(
                "cart,cat,cats",
                string.Join(
                    ',',
                    VocabularyCatalogPolicy
                        .Nearby(words, "CATT")
                        .Select(word => word.Id)
                )
            );
            Equal(0, VocabularyCatalogPolicy.Nearby(words, "ca").Length);
            Equal(
                0,
                VocabularyCatalogPolicy
                    .Nearby(words, new string('a', 33))
                    .Length
            );
        });

    private static async Task Pagination()
    {
        var words = Enumerable
            .Range(1, 25)
            .Select(number =>
                Word(
                    $"word-{number:00}",
                    $"word{number:00}",
                    $"nghĩa {number}",
                    number <= 21 ? "A1" : "C1"
                )
            )
            .ToArray();
        var service = new VocabularyLibraryService(
            new InMemoryVocabularyWords(words)
        );
        var page = await service.PageAsync(
            "cot-loi",
            "A1",
            null,
            null,
            null,
            99,
            default
        );
        Equal(25, page.Total);
        Equal(21, page.BankTotal);
        Equal(21, page.Count);
        Equal(2, page.Page);
        Equal(2, page.Pages);
        Equal("word-21", page.Items.Single().Id);
        Equal(0, page.Suggestions.Count);
        using var json = JsonDocument.Parse(
            JsonSerializer.Serialize(
                page,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)
            )
        );
        Equal(
            "total,bankTotal,count,page,pages,items,suggestions",
            string.Join(
                ',',
                json.RootElement.EnumerateObject()
                    .Select(property => property.Name)
            )
        );
        Equal(21, json.RootElement.GetProperty("bankTotal").GetInt32());
    }

    private static async Task SearchSuggestions()
    {
        var service = new VocabularyLibraryService(
            new InMemoryVocabularyWords(Word("hello", "hello", "xin chào"))
        );
        var page = await service.PageAsync(
            null,
            null,
            null,
            "hellp",
            "en",
            -1,
            default
        );
        Equal(0, page.Count);
        Equal(1, page.Page);
        Equal(1, page.Pages);
        Equal("hello", page.Suggestions.Single().Id);
        Equal(
            0,
            (await service.PageAsync("", null, null, "hellp", "en", 1, default))
                .Suggestions
                .Count
        );
        Equal(
            0,
            (
                await service.PageAsync(
                    null,
                    null,
                    null,
                    "hellp",
                    "vi",
                    1,
                    default
                )
            )
                .Suggestions
                .Count
        );
        Equal(
            "hello",
            (await service.DictionaryAsync("xin chao", "vi", default))
                .Single()
                .Id
        );
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            service.DictionaryAsync(null, "de", default)
        );
    }

    private static Task PracticeQuestions() =>
        Sync(() =>
        {
            var word = Word("bank", "bank", "ngân hàng") with
            {
                Senses = [new("river-bank", "bờ sông", "noun", null, null)],
            };
            VocabularyWord[] words =
            [
                word,
                Word("own-meaning", "credit", "NGAN HANG"),
                Word("own-sense", "shore", "bo song"),
                Word("cat", "cat", "con mèo"),
                Word("cat-duplicate", "kitten", "CON MEO"),
                Word("chair", "chair", "cái ghế"),
                Word("house", "house", "ngôi nhà"),
                Word("run", "run", "chạy") with
                {
                    Type = "verb",
                },
            ];
            var first = VocabularyPracticeFactory.Create(
                word,
                words,
                "meaning"
            );
            var repeated = VocabularyPracticeFactory.Create(
                word,
                words,
                "meaning"
            );
            Equal("choice", first.Type);
            Equal(word.Vi, first.Correct);
            Equal(4, first.Options!.Length);
            Equal(
                true,
                first
                    .Options.ToHashSet()
                    .SetEquals(["cái ghế", "con mèo", "ngân hàng", "ngôi nhà"])
            );
            Equal(
                string.Join(',', first.Options),
                string.Join(',', repeated.Options!)
            );
            var spelling = VocabularyPracticeFactory.Create(
                word,
                words,
                "spell"
            );
            Equal(word.Vi, spelling.Prompt);
            Equal(word.En, spelling.Accepted!.Single());
            Equal(
                "confirm",
                VocabularyPracticeFactory.Create(word, words, "flash").Type
            );
            Equal(
                "rating",
                VocabularyPracticeFactory.Create(word, words, "review").Type
            );
            UseCaseError(400, "academic.invalid", () =>
                VocabularyPracticeFactory.Create(word, words, "unknown")
            );
        });
}
