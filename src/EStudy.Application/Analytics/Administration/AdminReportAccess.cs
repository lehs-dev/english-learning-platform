using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Analytics.Administration;

public static class AdminReportAccess
{
    public static void Require(Actor actor)
    {
        if (!actor.Has(Permissions.Review))
            throw new UseCaseException(
                403,
                "academic.admin_report_forbidden",
                "Bạn không có quyền xem báo cáo quản trị."
            );
    }
}
