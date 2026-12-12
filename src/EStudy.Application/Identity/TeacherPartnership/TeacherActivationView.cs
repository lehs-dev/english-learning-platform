namespace EStudy.Application.Identity;

public sealed record TeacherActivationView(
    Guid TeacherId,
    string Username,
    string ActivationState
);
