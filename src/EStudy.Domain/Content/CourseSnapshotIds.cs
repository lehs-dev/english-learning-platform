using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

internal static class CourseSnapshotIds
{
    // Only version-owned entities need fresh identifiers. Topic and media assets are shared.
    public static IEnumerable<Guid> Enumerate(CourseVersion source)
    {
        yield return source.Id;
        foreach (var section in source.Sections)
        {
            yield return section.Id;
            foreach (var lesson in section.Lessons)
            {
                yield return lesson.Id;
                foreach (var block in lesson.Blocks)
                {
                    yield return block.Id;
                    if (block.Exercise is { } exercise)
                        yield return exercise.Id;
                }
            }
        }
    }

    public static void Validate(
        CourseVersion source,
        IReadOnlyDictionary<Guid, Guid> physicalIds
    )
    {
        ArgumentNullException.ThrowIfNull(physicalIds);
        var sectionIds = new HashSet<Guid>();
        var lessonIds = new HashSet<Guid>();
        foreach (var section in source.Sections)
        {
            RequireLogicalId(section.LogicalId, sectionIds);
            foreach (var lesson in section.Lessons)
                RequireLogicalId(lesson.LogicalId, lessonIds);
        }

        var reserved = new HashSet<Guid> { Guid.Empty, source.CourseId };
        reserved.UnionWith(sectionIds);
        reserved.UnionWith(lessonIds);
        var sourceIds = Enumerate(source).ToArray();
        reserved.UnionWith(sourceIds);
        if (
            physicalIds.Count != sourceIds.Length
            || sourceIds.Distinct().Count() != sourceIds.Length
            || sourceIds.Any(id => !physicalIds.ContainsKey(id))
            || physicalIds.Values.Any(id => !reserved.Add(id))
        )
            throw new DomainException(
                "content.invalid_id",
                "Each snapshot entity requires a distinct new physical identifier."
            );
    }

    private static void RequireLogicalId(
        Guid? logicalId,
        HashSet<Guid> knownIds
    )
    {
        if (logicalId is not { } id || id == Guid.Empty || !knownIds.Add(id))
            throw new DomainException(
                "content.logical_identity_required",
                "Every source section and lesson needs a known, unique logical identifier."
            );
    }
}
