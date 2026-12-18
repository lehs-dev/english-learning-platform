namespace EStudy.Application.Retention.Cards;

public interface IFlashcardQueries
{
    Task<List<SavedCard>> SavedAsync(Guid owner, CancellationToken ct);
    Task<long?> FirstSenseAsync(long word, CancellationToken ct);
}
