using EStudy.Domain.Identity;

namespace EStudy.Application.Identity.Accounts.Provisioning;

public sealed record TeacherLearnerLinkSnapshot(
    AccountAccessSnapshot? Account,
    bool HasTeacherLink,
    IReadOnlyList<TeacherApplicationStatus> Applications
);
