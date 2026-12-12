using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

// Server-observed, half-open interval. Never construct from client duration.
// The caller must first validate session ownership and active state.
public sealed record ObservedStudyInterval
{
    private ObservedStudyInterval(
        DateTimeOffset startUtc,
        DateTimeOffset endUtc
    )
    {
        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public DateTimeOffset StartUtc { get; }
    public DateTimeOffset EndUtc { get; }

    public static ObservedStudyInterval Between(
        DateTimeOffset previousObservation,
        DateTimeOffset observation
    )
    {
        var start = previousObservation.ToUniversalTime();
        var end = observation.ToUniversalTime();
        if (end < start)
            throw new DomainException(
                "engagement.clock_regression",
                "Observation cannot precede its start."
            );
        if (end - start > TimeSpan.FromSeconds(120))
            end = start.AddSeconds(120);
        return new(start, end);
    }
}
