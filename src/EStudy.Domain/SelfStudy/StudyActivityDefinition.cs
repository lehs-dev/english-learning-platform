namespace EStudy.Domain.SelfStudy;

public sealed record StudyActivityDefinition(
    string Id,
    string CompletionKey,
    string Module,
    string Title,
    string? Level,
    string Mode,
    int Version,
    StudyQuestion[] Items
)
{
    internal StudyActivityDefinition Copy() =>
        this with
        {
            Items = Items
                .Select(item =>
                    item with
                    {
                        Accepted = item.Accepted?.ToArray(),
                        Options = item.Options?.ToArray(),
                    }
                )
                .ToArray(),
        };
}
