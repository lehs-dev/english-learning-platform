namespace EStudy.Application.SelfStudy;

public interface IStudyDashboardQuery
{
    Task<object> DashboardAsync(Guid learner, CancellationToken ct);
}
