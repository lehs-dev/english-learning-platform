namespace EStudy.Application.Identity;

public sealed record TeacherPartnershipView(
    Guid AccountId,
    TeacherActivationView? Teacher,
    TeacherGrantView? Grant,
    IReadOnlyList<TeacherNoticeView> Notices
);
