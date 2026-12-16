using EStudy.Application.Common;

namespace EStudy.Application.Learning;

public static class ScoringPolicyErrors
{
    public static UseCaseException Stale() =>
        new(409, "policy.stale_revision", "Refresh the policy and retry.");
}
