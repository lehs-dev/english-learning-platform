namespace EStudy.Application.Analytics.Administration;

public sealed record AdminAuditPage(
    int Page,
    bool HasMore,
    IEnumerable<AdminAuditEntry> Items
);
