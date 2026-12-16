using System.Text.Json;
using EStudy.Application.Content;
using EStudy.Application.Content.QuestionBank;
using EStudy.Application.Identity;

namespace EStudy.Core.Tests.Content;

internal sealed class InMemoryQuestionBank
    : IQuestionBankPersistence,
        IQuizQuestionSource,
        IPrivilegedContentTransaction
{
    private readonly Dictionary<Guid, QuestionBankEntry> entries = [];
    internal int Writes { get; private set; }
    internal int Count => entries.Count;
    internal bool RejectSave { get; set; }

    public Task<QuestionBankEntry?> FindOwnedAsync(
        Guid teacherId,
        Guid questionId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            entries.TryGetValue(questionId, out var entry)
            && entry.TeacherId == teacherId
                ? Copy(entry)
                : null
        );

    public Task<
        IReadOnlyDictionary<Guid, QuestionBankEntry>
    > FindActiveOwnedAsync(
        Guid teacherId,
        Guid[] questionIds,
        CancellationToken ct
    ) =>
        Task.FromResult<IReadOnlyDictionary<Guid, QuestionBankEntry>>(
            entries
                .Values.Where(entry =>
                    entry.TeacherId == teacherId
                    && entry.ArchivedAt is null
                    && questionIds.Contains(entry.Id)
                )
                .ToDictionary(entry => entry.Id, Copy)
        );

    public Task<bool> TrySaveAsync(
        QuestionBankEntry entry,
        Guid? expectedRevision,
        CancellationToken ct
    )
    {
        if (
            RejectSave
            || (
                entries.TryGetValue(entry.Id, out var previous)
                    ? previous.Revision != expectedRevision
                    : expectedRevision.HasValue
            )
        )
            return Task.FromResult(false);
        entries[entry.Id] = Copy(entry);
        Writes++;
        return Task.FromResult(true);
    }

    public Task<T> ExecuteAsync<T>(
        Actor actor,
        string permission,
        Func<Actor, Task<T>> operation,
        CancellationToken ct
    ) => operation(actor);

    private static QuestionBankEntry Copy(QuestionBankEntry entry) =>
        JsonSerializer.Deserialize<QuestionBankEntry>(
            JsonSerializer.Serialize(entry)
        )!;
}
