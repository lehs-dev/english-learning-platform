using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Media;
using static EStudy.Application.Media.StudyMediaErrors;

namespace EStudy.Application.Media;

internal static class StudyMediaActorPolicy
{
    internal static void RequireTeacher(Actor actor, Guid expected)
    {
        if (
            expected != actor.Id
            || actor.AccountKind != "Teacher"
            || !actor.Has(Permissions.Create)
            || actor.Has(Permissions.AdminAccess)
        )
            throw AccountGovernanceAuthority.Denied();
    }
}
