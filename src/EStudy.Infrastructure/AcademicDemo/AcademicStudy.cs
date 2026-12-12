using EStudy.Application.Common;

namespace EStudy.Infrastructure.AcademicDemo;

public static class AcademicStudy
{
    internal static UseCaseException Invalid(string message) =>
        new(400, "academic.invalid", message);

    internal static UseCaseException Missing() =>
        new(
            404,
            "academic.not_found",
            "Không tìm thấy nội dung hoặc phiên học."
        );
}
