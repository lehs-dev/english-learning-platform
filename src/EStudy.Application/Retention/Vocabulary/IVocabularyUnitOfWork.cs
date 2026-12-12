namespace EStudy.Application.Retention;

public interface IVocabularyUnitOfWork
{
    Task CommitAsync(CancellationToken ct);
}
