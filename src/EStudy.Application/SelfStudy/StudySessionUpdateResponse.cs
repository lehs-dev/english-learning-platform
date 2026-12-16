namespace EStudy.Application.SelfStudy;

public sealed record StudySessionUpdateResponse(
    StudySessionResponse Session,
    bool Changed,
    int XpGranted
);
