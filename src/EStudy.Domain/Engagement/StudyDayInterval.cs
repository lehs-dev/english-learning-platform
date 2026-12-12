using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

public sealed class StudyDayInterval
{
    private StudyDayInterval() { }

    internal StudyDayInterval(
        Guid id,
        Guid studyDayId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc
    )
    {
        if (id == Guid.Empty)
            throw new DomainException(
                "engagement.invalid_identity",
                "Study interval identity is required."
            );
        Id = id;
        StudyDayId = studyDayId;
        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public Guid Id { get; private set; }
    public Guid StudyDayId { get; private set; }
    public DateTimeOffset StartUtc { get; private set; }
    public DateTimeOffset EndUtc { get; private set; }

    internal void Extend(DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        StartUtc = startUtc;
        EndUtc = endUtc;
    }
}
