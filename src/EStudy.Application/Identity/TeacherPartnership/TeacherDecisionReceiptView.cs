namespace EStudy.Application.Identity;

public sealed record TeacherDecisionReceiptView(
    Guid ApplicationId,
    Guid Revision,
    string Status,
    Guid? TeacherId
);
