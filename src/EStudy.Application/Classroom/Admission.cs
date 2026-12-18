namespace EStudy.Application.Classroom;

public sealed record Admission(
    long Id,
    long ClassId,
    Guid LearnerId,
    string State,
    DateTime RequestedAt,
    DateTime? JoinedAt,
    DateTime? EndedAt,
    byte[] Stamp
);
