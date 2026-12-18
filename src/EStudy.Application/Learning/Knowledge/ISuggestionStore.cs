namespace EStudy.Application.Learning.Knowledge;

public interface ISuggestionStore
{
    Task<List<PracticeOption>> OptionsAsync(
        Guid owner,
        DateOnly? day,
        CancellationToken ct
    );
    Task<int> MinutesAsync(Guid owner, CancellationToken ct);
    Task SkipAsync(Guid owner, long unit, DateOnly day, CancellationToken ct);
}
