using EStudy.Application.Common;

namespace EStudy.Application.Classroom;

public static class ClassroomAccess
{
    public static void RequireCurrent(byte[]? actual, byte[]? expected)
    {
        if (
            actual is not { Length: 8 }
            || expected is null
            || !actual.AsSpan().SequenceEqual(expected)
        )
            throw new UseCaseException(
                409,
                "platform.stale_revision",
                "The resource changed. Reload it before writing."
            );
    }

    public static UseCaseException Missing() =>
        new(
            404,
            "classroom.not_found",
            "The requested resource is unavailable."
        );

    public static string Reason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 600)
            throw new UseCaseException(
                400,
                "classroom.invalid_reason",
                "Provide a reason of up to 600 characters."
            );
        return reason.Trim();
    }
}
