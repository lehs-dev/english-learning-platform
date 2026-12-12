using System.Text.Json;
using EStudy.Application.Content.QuestionBank;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Content;

internal static class QuestionBankCharacterizationTests
{
    private static readonly Actor Teacher = new(
        Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        new HashSet<string> { Permissions.Create },
        "Teacher"
    );
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );
    private static readonly JsonSerializerOptions Json = new(
        JsonSerializerDefaults.Web
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Question-bank characterization",
            (
                "Question updates preserve omitted explanation and clear explicit null",
                ExplanationPatchSemantics
            ),
            (
                "Question revision conflicts and failed commits preserve the previous record",
                RevisionAndCommitConflicts
            ),
            (
                "Question clone and archive preserve IDs, ownership and revision rules",
                CloneAndArchive
            ),
            (
                "Question validation rejects duplicate options and non-teacher authors",
                ValidationAndAuthorization
            )
        );

    private static (
        QuestionBankCommandService Service,
        InMemoryQuestionBank Store
    ) Create()
    {
        var store = new InMemoryQuestionBank();
        return (new(store, store, new TestClock(Now)), store);
    }

    private static SaveQuestionRequest Request(Guid? revision = null) =>
        new(
            " Choose an answer ",
            [" A ", "B", "C", "D"],
            0,
            revision,
            Level: " a1 "
        );

    private static async Task ExplanationPatchSemantics()
    {
        var (service, _) = Create();
        var created = await service.SaveAsync(
            Teacher,
            null,
            Request() with
            {
                Explanation = " Explanation ",
            },
            default
        );
        Equal("Choose an answer", created.Prompt);
        Equal("A1", created.Level);
        Equal("A", created.Options[0]);
        var omitted = JsonSerializer.Deserialize<SaveQuestionRequest>(
            $$"""
            {"prompt":"Updated", "options":["A","B","C","D"], "correctIndex":0, "level":"A1", "revision":"{{created.Revision}}"}
            """,
            Json
        )!;
        var updated = await service.SaveAsync(
            Teacher,
            created.Id,
            omitted,
            default
        );
        Equal("Explanation", updated.Explanation);
        var cleared = JsonSerializer.Deserialize<SaveQuestionRequest>(
            $$"""
            {"prompt":"Updated", "options":["A","B","C","D"], "correctIndex":0, "level":"A1", "revision":"{{updated.Revision}}", "explanation":null}
            """,
            Json
        )!;
        var result = await service.SaveAsync(
            Teacher,
            created.Id,
            cleared,
            default
        );
        Equal(null, result.Explanation);
        using var body = JsonDocument.Parse(
            JsonSerializer.Serialize(cleared, Json)
        );
        Equal(
            false,
            body.RootElement.TryGetProperty("explanationSpecified", out _)
        );
    }

    private static async Task RevisionAndCommitConflicts()
    {
        var (service, store) = Create();
        var created = await service.SaveAsync(
            Teacher,
            null,
            Request(),
            default
        );
        await UseCaseErrorAsync(409, "academic.question_changed", () =>
            service.SaveAsync(
                Teacher,
                created.Id,
                Request(Guid.NewGuid()),
                default
            )
        );
        store.RejectSave = true;
        await UseCaseErrorAsync(409, "academic.question_changed", () =>
            service.SaveAsync(
                Teacher,
                created.Id,
                Request(created.Revision) with
                {
                    Prompt = "Different",
                },
                default
            )
        );
        Equal(1, store.Writes);
        var persisted = await store.FindOwnedAsync(
            Teacher.Id,
            created.Id,
            default
        );
        Equal(created.Prompt, persisted!.Prompt);
        Equal(created.Revision, persisted.Revision);
    }

    private static async Task CloneAndArchive()
    {
        var (service, store) = Create();
        var original = await service.SaveAsync(
            Teacher,
            null,
            Request(),
            default
        );
        var clone = await service.CloneAsync(
            Teacher,
            original.Id,
            new(original.Revision),
            default
        );
        Equal(false, original.Id == clone.Id);
        Equal(original.Prompt, clone.Prompt);
        Equal(2, store.Count);
        await service.ArchiveAsync(
            Teacher,
            original.Id,
            new(original.Revision),
            default
        );
        var archived = await store.FindOwnedAsync(
            Teacher.Id,
            original.Id,
            default
        );
        Equal(Now, archived!.ArchivedAt);
        await UseCaseErrorAsync(409, "academic.question_changed", () =>
            service.ArchiveAsync(
                Teacher,
                original.Id,
                new(original.Revision),
                default
            )
        );
        await UseCaseErrorAsync(404, "academic.not_found", () =>
            service.CloneAsync(
                Teacher with
                {
                    Id = Guid.NewGuid(),
                },
                clone.Id,
                new(clone.Revision),
                default
            )
        );
    }

    private static async Task ValidationAndAuthorization()
    {
        var (service, store) = Create();
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            service.SaveAsync(
                Teacher,
                null,
                Request() with
                {
                    Options = [" A ", "a", "C", "D"],
                },
                default
            )
        );
        await UseCaseErrorAsync(403, "academic.question_bank_forbidden", () =>
            service.SaveAsync(
                Teacher with
                {
                    AccountKind = "Learner",
                },
                null,
                Request(),
                default
            )
        );
        Equal(0, store.Writes);
    }
}
