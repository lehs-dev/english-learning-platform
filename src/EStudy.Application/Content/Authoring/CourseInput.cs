using EStudy.Application.Common;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public static class CourseInput
{
    // Enum.TryParse also accepts numeric and comma-separated values. Only CEFR codes are valid.
    public static bool TryParseLevel(string? level, out ProficiencyLevel parsed)
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(level))
            return false;
        var trimmed = level.Trim();
        if (
            !Enum.GetNames<ProficiencyLevel>()
                .Contains(trimmed, StringComparer.OrdinalIgnoreCase)
        )
            return false;
        return Enum.TryParse(trimmed, true, out parsed);
    }

    public static IReadOnlyList<Topic> ResolveTopics(
        IReadOnlyList<string>? topicSlugs
    )
    {
        if (topicSlugs is null || topicSlugs.Count == 0)
            return [];
        var normalized = topicSlugs
            .Select(s => s?.Trim().ToLowerInvariant())
            .ToArray();
        if (
            normalized.Any(string.IsNullOrWhiteSpace)
            || normalized.Distinct().Count() != normalized.Length
        )
            throw new UseCaseException(
                400,
                "content.invalid_topic",
                "Topics must be distinct."
            );
        if (normalized.Length > Topic.MaxPerCourse)
            throw new UseCaseException(
                400,
                "content.invalid_topic",
                $"Choose at most {Topic.MaxPerCourse} topics."
            );
        var topics = new List<Topic>();
        foreach (var slug in normalized)
        {
            if (!Topic.TryFromSlug(slug, out var topic))
                throw new UseCaseException(
                    400,
                    "content.invalid_topic",
                    $"Unknown topic: {slug}. Choose from the predefined list."
                );
            topics.Add(topic);
        }
        return topics;
    }

    internal static ExerciseType ParseExerciseType(string? type) =>
        type?.Trim().ToLowerInvariant() switch
        {
            "mcq" => ExerciseType.Mcq,
            "fill-blank" => ExerciseType.FillBlank,
            "typing" => ExerciseType.Typing,
            _ => throw new UseCaseException(
                400,
                "content.invalid_exercise",
                "Choose mcq, fill-blank or typing."
            ),
        };
}
