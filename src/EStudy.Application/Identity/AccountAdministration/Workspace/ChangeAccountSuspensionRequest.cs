namespace EStudy.Application.Identity.Administration;

public sealed record ChangeAccountSuspensionRequest(
    Guid Revision,
    bool Suspend,
    string Reason
);
