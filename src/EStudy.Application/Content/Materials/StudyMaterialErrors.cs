using EStudy.Application.Common;

namespace EStudy.Application.Content.Materials;

public static class StudyMaterialErrors
{
    public static UseCaseException Invalid(string message) =>
        new(400, "academic.invalid", message);

    public static UseCaseException Missing() =>
        new(
            404,
            "academic.not_found",
            "Không tìm thấy nội dung hoặc phiên học."
        );

    public static UseCaseException Changed() =>
        new(
            409,
            "academic.material_changed",
            "Học liệu đã thay đổi. Hãy tải lại trước khi lưu."
        );

    public static UseCaseException Denied() =>
        new(
            403,
            "academic.material_denied",
            "Bạn chưa được cấp quyền quản lý học liệu tự học."
        );
}
