using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Configuration;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using EStudy.Infrastructure.SelfStudy.Profiles;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal static class TeacherProfileProjection
{
    internal static TeacherProfileView View(
        TeacherPublicProfile p,
        TeacherProfileSnapshot? snapshot,
        bool visible
    ) =>
        new(
            p.Id,
            p.Revision,
            p.Status.ToString(),
            p.DisplayName,
            p.Introduction,
            p.Specialties,
            p.Experience,
            Levels(p.Levels),
            p.ReviewReason,
            visible,
            snapshot is null ? null : Public(snapshot),
            p.Qualifications,
            p.AvatarId.HasValue
        );

    internal static PublicTeacherProfile Public(TeacherProfileSnapshot s) =>
        new(
            s.ProfileId,
            s.DisplayName,
            s.Introduction,
            s.Specialties,
            s.Experience,
            Levels(s.Levels),
            s.Qualifications,
            s.AvatarId.HasValue
        );

    internal static string[] Levels(string value) =>
        value.Split('|', StringSplitOptions.RemoveEmptyEntries);
}
