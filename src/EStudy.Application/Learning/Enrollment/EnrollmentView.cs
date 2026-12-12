namespace EStudy.Application.Learning;

public sealed record EnrollmentView(
    Guid AccountId,
    EnrollmentDto? Enrollment,
    EnrollmentDto? PinnedEnrollment = null
);
