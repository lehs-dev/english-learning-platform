namespace EStudy.Application.Identity;

public interface ITimeZoneCatalogue
{
    IReadOnlyList<string> Ids { get; }
    bool IsValid(string? id);
}
