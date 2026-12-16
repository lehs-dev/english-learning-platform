using EStudy.Application.Common;

namespace EStudy.Application.Identity.AccountAdministration.Mutations;

public static class GovernanceMutationErrors
{
    public static UseCaseException Conflict(string code, string message) =>
        new(409, code, message);

    public static UseCaseException Missing() =>
        new(
            404,
            "identity.governance_target_not_found",
            "Governance target not found."
        );
}
