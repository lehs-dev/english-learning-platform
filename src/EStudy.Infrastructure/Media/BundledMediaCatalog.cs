using System.Text.Json;
using EStudy.Application.Media;

namespace EStudy.Infrastructure.Media;

/// <summary>Reads the checked-in manifest used for both authorization and development seeding.</summary>
internal static class BundledMediaCatalog
{
    private const string ResourcePrefix =
        "EStudy.Infrastructure.Media.BundledAssets.";
    private static readonly Lazy<
        IReadOnlyDictionary<string, BundledLessonMedia>
    > Manifest = new(() =>
    {
        using var stream = OpenFile("manifest.json");
        return JsonSerializer.Deserialize<
            Dictionary<string, BundledLessonMedia>
        >(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    });

    internal static IReadOnlyDictionary<string, BundledLessonMedia> Lessons =>
        Manifest.Value;

    internal static Stream OpenFile(string name) =>
        typeof(BundledMediaCatalog).Assembly.GetManifestResourceStream(
            ResourcePrefix + name
        )
        ?? throw new InvalidOperationException(
            $"Missing bundled media resource {name}."
        );

    internal static MediaUsageRights? FindRights(string sha256, string mime)
    {
        bool Matches(BundledMediaFile file) =>
            file.Mime == mime
            && file.Sha256.Equals(sha256, StringComparison.OrdinalIgnoreCase);
        var media = Lessons.Values.FirstOrDefault(lesson =>
            Matches(lesson.Primary) || Matches(lesson.Transcript)
        );
        return media is null ? null : RightsFor(media);
    }

    internal static MediaUsageRights RightsFor(BundledLessonMedia media) =>
        new(
            "EStudy-Authored-Development-Demo",
            "EStudyOwned: Original EStudy lesson script and graphics, offline eSpeak NG narration.",
            $"EStudy · {media.Title}"
        );
}
