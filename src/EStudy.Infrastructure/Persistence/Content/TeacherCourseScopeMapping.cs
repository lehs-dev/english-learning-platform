using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class TeacherCourseScopeMapping
{
    internal static void ConfigureTeacherCourseScopes(this ModelBuilder model)
    {
        model.Entity<TeacherCourseScope>(b =>
        {
            b.ToTable("TeacherCourseScopes", "content");
            b.HasKey(x => new { x.TeacherId, x.CourseId });
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.HasIndex(x => new { x.CourseId, x.TeacherId });
            b.HasOne<TeacherAccountLink>()
                .WithMany()
                .HasForeignKey(x => x.TeacherId)
                .HasPrincipalKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(x => new { x.CourseId, x.AnchorVersionId })
                .HasPrincipalKey(x => new { x.CourseId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.ChangedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
