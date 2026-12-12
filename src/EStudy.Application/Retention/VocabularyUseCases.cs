using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Retention;

namespace EStudy.Application.Retention;

public sealed record VocabularyEntryDto(Guid Id, string LanguageCode, string SenseKey, string DisplayTerm, string NormalizedTerm,
    string Meaning, string? PartOfSpeech, string? Ipa, string? Example, string Source, string LicenseCode,
    string Attribution, string? AudioUrl, string? AudioAccent, string? AudioSource, string? AudioLicenseCode,
    string? AudioAttribution);

public sealed record LearnerVocabularyDto(Guid Id, Guid EntryId, int Stage, DateTimeOffset DueAt,
    DateTimeOffset AddedAt, string PolicyVersion, bool IsSuspended, Guid Revision);
public sealed record BankItemDto(LearnerVocabularyDto Item, VocabularyEntryDto? Entry);
public sealed record VocabularyPage<T>(Guid AccountId, IReadOnlyList<T> Items, bool HasMore);
public sealed record VocabularyAddInput(Guid ExpectedAccountId);

public interface IVocabularyRepository
{
    Task<VocabularyEntry?> FindEntryAsync(Guid entryId, CancellationToken ct);
    Task<LearnerVocabulary?> FindAsync(Guid userId, Guid entryId, CancellationToken ct);
    void Add(LearnerVocabulary item);
}
public interface IVocabularyQueries
{
    Task<IReadOnlyList<VocabularyEntryDto>> EntriesAsync(string? languageCode, string? normalizedPrefix, int skip, int take, CancellationToken ct);
    Task<IReadOnlyList<BankItemDto>> BankAsync(Guid userId, int skip, int take, CancellationToken ct);
}
public interface IVocabularyUnitOfWork
{
    Task CommitAsync(CancellationToken ct);
}

public sealed class VocabularyUseCases(IVocabularyRepository repository, IVocabularyQueries queries,
    IVocabularyUnitOfWork unitOfWork, LearnerOnboarding onboarding, TimeProvider clock)
{
    private const int PageSize = 50;

    public async Task<VocabularyPage<VocabularyEntryDto>> EntriesAsync(Actor actor, string? q, int page, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var skip = Skip(page);
        string? prefix;
        try
        {
            prefix = string.IsNullOrEmpty(q) || (q.All(c => c == ' ')) ? null : VocabularyEntry.NormalizeTerm(q);
        }
        catch (DomainException ex) { throw new UseCaseException(400, ex.Code, ex.Message); }
        if (q is { Length: > 200 })
            throw new UseCaseException(400, "retention.invalid_term", "Query is too long.");
        var rows = await queries.EntriesAsync(null, prefix, skip, PageSize + 1, ct);
        return new(actor.Id, rows.Take(PageSize).ToArray(), rows.Count > PageSize);
    }

    public async Task<VocabularyEntryDto> EntryAsync(Actor actor, Guid entryId, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        return ToDto(await RequireEntryAsync(entryId, ct));
    }

    public async Task<VocabularyPage<BankItemDto>> BankAsync(Actor actor, int page, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var rows = await queries.BankAsync(actor.Id, Skip(page), PageSize + 1, ct);
        return new(actor.Id, rows.Take(PageSize).ToArray(), rows.Count > PageSize);
    }

    public async Task<LearnerVocabularyDto> AddAsync(Actor actor, Guid entryId, VocabularyAddInput input, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (input.ExpectedAccountId != actor.Id)
            throw new UseCaseException(409, "retention.account_changed", "Account changed. Reload before saving.");
        var existing = await repository.FindAsync(actor.Id, entryId, ct);
        if (existing is not null && !existing.IsSuspended)
            return ToDto(existing);
        var entry = await RequireEntryAsync(entryId, ct);
        if (existing is not null)
        {
            existing.SetSuspended(false, Guid.NewGuid());
            try
            {
                await unitOfWork.CommitAsync(ct);
            }
            catch (UseCaseException ex) when (ex.Code == "retention.bank_changed")
            {
                var winner = await repository.FindAsync(actor.Id, entryId, ct);
                if (winner is not null && !winner.IsSuspended)
                    return ToDto(winner);
                throw;
            }
            return ToDto(existing);
        }

        var item = LearnerVocabulary.Add(Guid.NewGuid(), actor.Id, entry, Guid.NewGuid(), clock.GetUtcNow());
        repository.Add(item);
        try
        {
            await unitOfWork.CommitAsync(ct);
        }
        catch (UseCaseException ex) when (ex.Code == "retention.already_added")
        {
            var winner = await repository.FindAsync(actor.Id, entryId, ct);
            if (winner is not null)
                return ToDto(winner);
            throw;
        }
        return ToDto(item);
    }

    private async Task<VocabularyEntry> RequireEntryAsync(Guid entryId, CancellationToken ct)
    {
        var entry = entryId == Guid.Empty ? null : await repository.FindEntryAsync(entryId, ct);
        if (entry is null || entry.RetiredAt is not null)
            throw new UseCaseException(404, "retention.entry_not_found", "Vocabulary entry not found.");
        return entry;
    }

    private static int Skip(int page) => page is >= 1 and <= 10000 ? (page - 1) * PageSize :
        throw new UseCaseException(400, "retention.invalid_page", "Page must be between 1 and 10000.");

    public static VocabularyEntryDto ToDto(VocabularyEntry entry) => new(entry.Id, entry.LanguageCode, entry.SenseKey,
        entry.DisplayTerm, entry.NormalizedTerm, entry.Meaning, entry.PartOfSpeech, entry.Ipa, entry.Example, entry.Source, entry.LicenseCode,
        entry.Attribution, entry.AudioUrl, entry.AudioAccent, entry.AudioSource, entry.AudioLicenseCode, entry.AudioAttribution);
    public static LearnerVocabularyDto ToDto(LearnerVocabulary item) => new(item.Id, item.EntryId, item.Stage,
        item.DueAt, item.AddedAt, item.PolicyVersion, item.IsSuspended, item.Revision);
}
