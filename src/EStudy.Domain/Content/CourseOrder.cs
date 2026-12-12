using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

// Resolve a complete permutation before mutating any positions.
internal static class CourseOrder
{
    public static T[] Resolve<T>(
        IReadOnlyCollection<T> items,
        IReadOnlyList<Guid>? ids,
        Func<T, Guid> key
    )
    {
        if (ids is null || ids.Count != items.Count)
            throw InvalidOrder();

        var remaining = items.ToDictionary(key);
        var ordered = new T[ids.Count];
        for (var index = 0; index < ids.Count; index++)
        {
            if (!remaining.Remove(ids[index], out var item))
                throw InvalidOrder();
            ordered[index] = item;
        }
        return ordered;
    }

    private static DomainException InvalidOrder() =>
        new(
            "content.invalid_order",
            "The ordered list must contain each item exactly once."
        );
}
