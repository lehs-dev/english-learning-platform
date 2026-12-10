using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal static class TeacherAccessQuery
{
    internal static IQueryable<Guid> EligibleTeachers(StudyDbContext db, string permission) =>
        from state in db.AccountStates.AsNoTracking()
        join user in db.Users.AsNoTracking() on state.UserId equals user.Id
        where state.AccountKind == "Teacher" && state.ActivationState == "Active" && !state.IsSuspended &&
            state.ActivatedAt != null && user.PasswordHash != null && user.SecurityStamp != null &&
            db.Set<TeacherAccountLink>().Any(l => l.TeacherId == state.UserId) &&
            (from m in db.UserRoles
             join g in db.Set<GovernedRoleGrant>() on m.RoleId equals g.RoleId
             where m.UserId == state.UserId && g.PermissionCode == permission &&
                 !db.Set<RoleGovernanceState>().Any(s => s.RoleId == m.RoleId && s.ArchivedAt != null)
             select g.RoleId).Any() &&
            !(from m in db.UserRoles
              join claim in db.RoleClaims on m.RoleId equals claim.RoleId
              where m.UserId == state.UserId && EF.Functions.Collate(claim.ClaimType!, "Latin1_General_100_BIN2") == "permission" &&
                  EF.Functions.Collate(claim.ClaimValue!, "Latin1_General_100_BIN2") == Permissions.AdminAccess &&
                  !db.Set<RoleGovernanceState>().Any(s => s.RoleId == m.RoleId && s.ArchivedAt != null)
              select m.RoleId).Any()
        select state.UserId;

    internal static IQueryable<TeacherPublicProfile> VisibleProfiles(StudyDbContext db) =>
        from profile in db.Set<TeacherPublicProfile>().AsNoTracking()
        join epoch in db.Set<AccountGovernanceState>().AsNoTracking() on profile.TeacherId equals epoch.UserId
        where EligibleTeachers(db, Permissions.ManageOwnTeacherProfile).Contains(profile.TeacherId) &&
            profile.VisibleEpoch == epoch.AuthorizationEpoch && profile.ApprovedSnapshotId != null &&
            db.Set<TeacherProfileSnapshot>().Any(snapshot => snapshot.Id == profile.ApprovedSnapshotId &&
                snapshot.ProfileId == profile.Id && snapshot.Outcome == TeacherProfileStatus.Approved)
        select profile;
}
