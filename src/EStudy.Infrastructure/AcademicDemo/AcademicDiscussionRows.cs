using EStudy.Domain.Content;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

internal sealed class AcademicDiscussionComment
{
    public Guid Id { get; init; }
    public Guid CourseVersionId { get; init; }
    public Guid LessonId { get; init; }
    public Guid AuthorId { get; init; }
    public string AuthorKind { get; init; } = "";
    public Guid? ParentId { get; init; }
    public string Text { get; set; } = "";
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? EditedAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public Guid Revision { get; set; }
}

internal sealed class AcademicDiscussionReport
{
    public Guid Id { get; init; }
    public Guid CommentId { get; init; }
    public Guid ReporterId { get; init; }
    public string Reason { get; init; } = "";
    public DateTimeOffset CreatedAt { get; init; }
    public Guid? ModeratorId { get; set; }
    public DateTimeOffset? InvestigationAt { get; set; }
    public string? InvestigationNote { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public bool? HiddenOnResolution { get; set; }
    public string? Resolution { get; set; }
    public Guid Revision { get; set; }
}

internal static class AcademicDiscussionMapping
{
    public static void ConfigureAcademicDiscussion(this ModelBuilder builder)
    {
        builder.Entity<AcademicDiscussionComment>(b =>
        {
            b.ToTable("DiscussionComments", "academic");
            b.Property(comment => comment.Id).ValueGeneratedNever();
            b.Property(comment => comment.AuthorKind).HasMaxLength(16);
            b.Property(comment => comment.Text).HasMaxLength(2000);
            b.Property(comment => comment.Revision).IsConcurrencyToken();
            b.HasIndex(comment => new { comment.CourseVersionId, comment.LessonId, comment.ParentId, comment.CreatedAt });
            b.HasOne<CourseVersion>().WithMany().HasForeignKey(comment => comment.CourseVersionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Lesson>().WithMany().HasForeignKey(comment => comment.LessonId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(comment => comment.AuthorId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AcademicDiscussionComment>().WithMany().HasForeignKey(comment => comment.ParentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AcademicDiscussionReport>(b =>
        {
            b.ToTable("DiscussionReports", "academic");
            b.Property(report => report.Id).ValueGeneratedNever();
            b.Property(report => report.Reason).HasMaxLength(500);
            b.Property(report => report.Resolution).HasMaxLength(500);
            b.Property(report => report.InvestigationNote).HasMaxLength(500);
            b.Property(report => report.Revision).IsConcurrencyToken();
            b.HasIndex(report => new { report.CommentId, report.ReporterId }).IsUnique();
            b.HasIndex(report => new { report.ResolvedAt, report.CreatedAt });
            b.HasOne<AcademicDiscussionComment>().WithMany().HasForeignKey(report => report.CommentId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(report => report.ReporterId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(report => report.ModeratorId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
