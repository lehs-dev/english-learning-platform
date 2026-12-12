namespace EStudy.Application.Content;

public interface ICourseVersionAccess
{
    Task<bool> IsBlockedAsync(Guid courseVersionId, CancellationToken ct);
}
