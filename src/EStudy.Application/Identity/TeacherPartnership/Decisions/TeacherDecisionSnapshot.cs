namespace EStudy.Application.Identity.TeacherPartnership;

public sealed record TeacherDecisionSnapshot(
    Guid ApplicationId,
    Guid RequestId,
    Guid ExpectedRevision,
    Guid Revision,
    Guid ActorId,
    Guid? TeacherId
);
