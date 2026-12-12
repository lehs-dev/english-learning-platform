using EStudy.Application.Common;
using EStudy.Domain.Common;

namespace EStudy.Application.Learning;

public static class TeacherGuidanceErrors
{
    public static void Change(Action operation)
    {
        try
        {
            operation();
        }
        catch (DomainException error)
        {
            throw new UseCaseException(
                error.Code.StartsWith(
                    "guided.invalid",
                    StringComparison.Ordinal
                )
                    ? 400
                    : 409,
                error.Code,
                error.Message
            );
        }
    }

    public static void ExpectAccount(Guid actual, Guid expected)
    {
        if (actual != expected)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Refresh the current account."
            );
    }

    public static UseCaseException Missing() =>
        new(404, "guided.not_found", "Guided resource unavailable.");

    public static UseCaseException Conflict(string code = "guided.conflict") =>
        new(409, code, "Guided state changed. Refresh and retry.");

    public static UseCaseException Denied() =>
        new(
            403,
            "identity.governance_forbidden",
            "Current governance authority is required."
        );
}
