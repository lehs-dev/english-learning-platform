using EStudy.Application.Identity;
using static EStudy.Application.Content.Materials.StudyMaterialErrors;

namespace EStudy.Application.Content.Materials;

public static class StudyMaterialAccess
{
    private static readonly string[] Modules =
    [
        "Typing",
        "Vocabulary",
        "Grammar",
        "Pronunciation",
        "Reading",
        "Video",
    ];

    public static void RequireRead(Actor actor)
    {
        if (
            actor.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !(
                actor.Has(Permissions.Publish)
                || actor.Has(Permissions.Unpublish)
                || actor.Has(Permissions.Review)
            )
        )
            throw Denied();
    }

    public static string ValidateId(string? id) =>
        id is { Length: > 0 and <= 240 } && !id.Any(char.IsControl)
            ? id
            : throw Invalid("Mã học liệu không hợp lệ.");

    public static string LearnerModule(string? module)
    {
        if (
            module is null
            || module == "Vocabulary"
            || !Modules.Contains(module)
        )
            throw Invalid("Chọn một nhóm học liệu hợp lệ.");
        return module;
    }
}
