namespace EStudy.Application.SelfStudy;

public sealed record StudyHistoryDetail(
    StudySessionResponse Session,
    IEnumerable<StudyXpAward> XpAwards,
    string XpReason
);
