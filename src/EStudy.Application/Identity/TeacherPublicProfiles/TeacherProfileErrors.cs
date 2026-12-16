using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

internal static class TeacherProfileErrors
{
    internal static void Change(Action action)
    {
        try
        {
            action();
        }
        catch (DomainException ex)
        {
            throw Translate(ex);
        }
    }

    internal static UseCaseException Translate(DomainException ex) =>
        new(
            ex.Code == "teacher_profile.invalid" ? 400 : 409,
            ex.Code,
            ex.Message
        );

    internal static void Expect(Guid actual, Guid expected)
    {
        if (actual != expected)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Refresh the current account."
            );
    }

    internal static UseCaseException Missing() =>
        new(404, "teacher_profile.not_found", "Teacher profile not found.");

    internal static UseCaseException Conflict() =>
        new(409, "teacher_profile.conflict", "Refresh the profile and retry.");
}
