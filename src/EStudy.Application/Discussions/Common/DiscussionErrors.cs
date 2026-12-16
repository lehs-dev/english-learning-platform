using EStudy.Application.Common;

namespace EStudy.Application.Discussions;

public static class DiscussionErrors
{
    public static UseCaseException Invalid(string message) =>
        new(400, "academic.invalid", message);

    public static UseCaseException Missing() =>
        new(
            404,
            "academic.not_found",
            "Không tìm thấy nội dung hoặc phiên học."
        );

    public static UseCaseException Conflict() =>
        new(
            409,
            "academic.discussion_conflict",
            "Nội dung đã thay đổi. Hãy tải lại và thử lại."
        );

    public static UseCaseException ModerationDenied() =>
        new(
            403,
            "academic.moderation_forbidden",
            "Bạn không có quyền xử lý báo cáo này."
        );

    public static UseCaseException CommentModerationDenied() =>
        new(
            403,
            "academic.moderation_forbidden",
            "Bạn không có quyền ẩn bình luận."
        );

    public static string RequiredText(string? value, int maximumLength) =>
        value?.Trim() is { Length: > 0 } text && text.Length <= maximumLength
            ? text
            : throw Invalid(
                $"Nội dung phải có từ 1 đến {maximumLength:N0} ký tự."
            );
}
