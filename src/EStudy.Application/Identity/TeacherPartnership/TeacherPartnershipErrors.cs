using EStudy.Application.Common;

namespace EStudy.Application.Identity.TeacherPartnership;

public static class TeacherPartnershipErrors
{
    public static UseCaseException Missing() =>
        new(
            404,
            "teacher_application.not_found",
            "Application or Teacher not found."
        );

    public static UseCaseException Conflict() =>
        new(
            409,
            "identity.activation_conflict",
            "Partnership state changed. Refresh before retrying."
        );

    public static UseCaseException Denied() =>
        new(
            403,
            "identity.partnership_forbidden",
            "Eligible current account required."
        );

    public static void ExpectAccount(Guid actual, Guid expected)
    {
        if (actual != expected)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Account changed; reload and retry."
            );
    }
}
