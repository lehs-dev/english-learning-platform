namespace EStudy.Application.Learning;

public static class SectionCompletionPolicy
{
    public static IReadOnlySet<Guid>? RequiredLessons(
        Guid currentVersionId,
        Guid logicalLessonId,
        IReadOnlyList<CompletionSectionOccurrence> occurrences,
        IReadOnlyList<CompletionSectionMember> members
    )
    {
        if (
            !occurrences.Any(section => section.VersionId == currentVersionId)
            || members.Any(lesson =>
                lesson.LogicalLessonId is null
                || lesson.LogicalLessonId == Guid.Empty
            )
        )
            return null;

        var current = occurrences.Single(section =>
            section.VersionId == currentVersionId
        );
        var required = members
            .Where(lesson => lesson.SectionId == current.SectionId)
            .Select(lesson => lesson.LogicalLessonId!.Value)
            .ToHashSet();
        // All lessons are required. A changed historical composition cannot establish a first award.
        if (
            required.Count == 0
            || !required.Contains(logicalLessonId)
            || occurrences.Any(section =>
                !required.SetEquals(
                    members
                        .Where(lesson => lesson.SectionId == section.SectionId)
                        .Select(lesson => lesson.LogicalLessonId!.Value)
                )
            )
        )
            return null;
        return required;
    }

    public static bool CrossesCompletionBoundary(
        IReadOnlySet<Guid> required,
        Guid completedLessonId,
        IReadOnlyList<Guid> prior
    ) =>
        !required.All(prior.Contains)
        && required.All(id => id == completedLessonId || prior.Contains(id));
}
