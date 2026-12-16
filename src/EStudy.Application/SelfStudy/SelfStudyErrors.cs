using EStudy.Application.Common;
using EStudy.Application.SelfStudy;

namespace EStudy.Application.SelfStudy;

public static class SelfStudyErrors
{
    public static UseCaseException Invalid(string message) =>
        new(400, "academic.invalid", message);

    public static UseCaseException Missing() =>
        new(
            404,
            "academic.not_found",
            "Không tìm thấy nội dung hoặc phiên học."
        );
}
