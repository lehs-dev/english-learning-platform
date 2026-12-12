using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public interface IAuthorizationContext
{
    bool IsDevelopment { get; }
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task<bool> IsGovernanceInitializedAsync(CancellationToken ct);
}
