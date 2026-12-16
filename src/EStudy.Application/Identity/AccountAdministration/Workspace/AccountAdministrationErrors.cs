using EStudy.Application.Common;

namespace EStudy.Application.Identity.Administration;

public static class AccountAdministrationErrors
{
    public static UseCaseException Changed() =>
        new(
            409,
            "academic.account_changed",
            "Tài khoản đã thay đổi. Hãy tải lại và thử lại."
        );
}
