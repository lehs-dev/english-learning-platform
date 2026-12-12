using EStudy.Application.Common;

namespace EStudy.Application.Identity.Accounts;

public static class AccountErrors
{
    public static UseCaseException InvalidLogin() =>
        new(
            401,
            "academic.invalid_credentials",
            "Thông tin đăng nhập chưa đúng hoặc tài khoản chưa thể đăng nhập."
        );

    public static UseCaseException InvalidEmail() =>
        new(400, "academic.invalid_email", "Nhập địa chỉ email hợp lệ.");

    public static UseCaseException InvalidPassword() =>
        new(
            400,
            "academic.invalid_password",
            "Mật khẩu phải dài 8–128 ký tự, có chữ hoa, chữ thường, chữ số và ký tự đặc biệt."
        );

    public static UseCaseException Denied() =>
        new(
            403,
            "academic.account_admin_forbidden",
            "Bạn không có quyền quản trị tài khoản."
        );

    public static UseCaseException Duplicate() =>
        new(
            409,
            "academic.duplicate_account",
            "Email đã thuộc một tài khoản demo."
        );

    public static UseCaseException Changed() =>
        new(
            409,
            "academic.account_changed",
            "Tài khoản đã thay đổi. Hãy tải lại."
        );

    public static UseCaseException LearnerLinkUnavailable() =>
        new(
            409,
            "academic.learner_link_unavailable",
            "Chọn học viên đang hoạt động, chưa liên kết và chưa có hồ sơ ứng tuyển đang xử lý."
        );
}
