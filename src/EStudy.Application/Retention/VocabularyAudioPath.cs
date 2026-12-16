namespace EStudy.Application.Retention;

// Existing wire and database representation of the media ID.
public static class VocabularyAudioPath
{
    private const string Prefix = "/api/v1/media/";

    public static string? Format(Guid? id) =>
        id is Guid asset ? $"{Prefix}{asset:D}" : null;

    public static Guid? Parse(string? path) =>
        path is not null
        && path.StartsWith(Prefix, StringComparison.Ordinal)
        && Guid.TryParseExact(path.AsSpan(Prefix.Length), "D", out var id)
        && id != Guid.Empty
            ? id
            : null;
}
