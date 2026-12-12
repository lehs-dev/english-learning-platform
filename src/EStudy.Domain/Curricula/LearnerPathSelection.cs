using EStudy.Domain.Common;

namespace EStudy.Domain.Curricula;

public sealed class LearnerPathSelection
{
    private LearnerPathSelection() { }

    public Guid Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public Guid CurriculumVersionId { get; private set; }
    public DateTimeOffset SelectedAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }

    public static LearnerPathSelection Select(
        Guid id,
        Guid learnerId,
        CurriculumVersion version,
        DateTimeOffset at
    )
    {
        if (id == Guid.Empty || learnerId == Guid.Empty)
            throw new DomainException(
                "curriculum.invalid_selection",
                "Selection and learner IDs are required."
            );
        if (version.PublishedAt is not { } publishedAt || publishedAt > at)
            throw new DomainException(
                "curriculum.version_unavailable",
                "Choose an available published path version."
            );
        return new()
        {
            Id = id,
            LearnerId = learnerId,
            CurriculumVersionId = version.Id,
            SelectedAt = at.ToUniversalTime(),
        };
    }

    public LearnerPathSelection SwitchTo(
        Guid selectionId,
        CurriculumVersion version,
        DateTimeOffset at
    )
    {
        if (EndedAt is not null || at < SelectedAt)
            throw new DomainException(
                "curriculum.selection_changed",
                "Reload the current path selection."
            );
        if (version.Id == CurriculumVersionId)
            return this;
        if (selectionId == Id)
            throw new DomainException(
                "curriculum.invalid_selection",
                "Switching paths requires a new selection identity."
            );

        var next = Select(selectionId, LearnerId, version, at);
        EndedAt = next.SelectedAt;
        return next;
    }
}
