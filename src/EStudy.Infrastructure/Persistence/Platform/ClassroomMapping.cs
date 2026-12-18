using EStudy.Domain.Classroom;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal static class ClassroomMapping
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<TeachingClass>(b =>
        {
            b.ToTable("Classes", "classroom", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Title).HasColumnType("nvarchar(180)");
            b.Property(x => x.Description).HasColumnType("nvarchar(1200)");
            b.Property(x => x.Gate).HasColumnType("varchar(12)");
            b.Property(x => x.CreatedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<ClassReview>(b =>
        {
            b.ToTable("ClassReviews", "classroom", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.SubmittedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Outcome).HasColumnType("varchar(12)");
            b.Property(x => x.DecidedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Reason).HasColumnType("nvarchar(800)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<ClassEnrollment>(b =>
        {
            b.ToTable("Enrollments", "classroom", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => new { x.ClassId, x.LearnerId });
            b.Property(x => x.State).HasColumnType("varchar(12)");
            b.Property(x => x.JoinedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.EndedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<LessonComment>(b =>
        {
            b.ToTable("Comments", "classroom", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Body).HasColumnType("nvarchar(2000)");
            b.Property(x => x.State).HasColumnType("varchar(10)");
            b.Property(x => x.CreatedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.EditedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.ModeratedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<ClassSection>(b =>
        {
            b.ToTable("Sections", "classroom", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => x.SectionKey);
            b.Property(x => x.SectionKey).ValueGeneratedNever();
            b.Property(x => x.Title).HasColumnType("nvarchar(180)");
        });
    }
}
