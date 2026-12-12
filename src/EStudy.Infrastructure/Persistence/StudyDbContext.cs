using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence.SelfStudy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

public sealed class StudyDbContext(DbContextOptions<StudyDbContext> options)
    : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<LearningProfile> LearningProfiles => Set<LearningProfile>();
    public DbSet<AccountState> AccountStates => Set<AccountState>();
    public DbSet<CourseVersion> CourseVersions => Set<CourseVersion>();
    public DbSet<EditorialReviewRequest> ReviewRequests =>
        Set<EditorialReviewRequest>();
    public DbSet<EditorialReviewSubmission> ReviewSubmissionAudits =>
        Set<EditorialReviewSubmission>();
    public DbSet<LegacyEditorialReviewEvidence> LegacyEditorialReviewEvidence =>
        Set<LegacyEditorialReviewEvidence>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<ContentBlock> ContentBlocks => Set<ContentBlock>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<AnswerSubmission> AnswerSubmissions => Set<AnswerSubmission>();
    public DbSet<SessionStartRequest> SessionStartRequests =>
        Set<SessionStartRequest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureScoringPolicies();
        builder.ConfigureIdentityGovernance();
        builder.ConfigureContributorProvenance();
        builder.ConfigureAdminMfa();
        builder.ConfigureVocabulary();
        builder.ConfigureVocabularyCollections();
        builder.ConfigureCurriculum();
        builder.ConfigureCourseAccess();
        builder.ConfigureStudyDays();
        builder.ConfigureDailyPlans();
        builder.ConfigureXpLedger();
        builder.ConfigureSelfStudy();
        builder.ConfigureLeaderboardModeration();
        builder.ConfigureReview();
        builder.ConfigureTeacherApplications();
        builder.ConfigureTeacherPartnership();
        builder.ConfigureTeacherPublicProfiles();
        builder.ConfigureTeacherGuidance();
        builder.ConfigureTeacherAssignments();
        builder.ConfigureCourseFeedback();
        builder.ConfigureTeacherCourseScopes();
        builder.ConfigureTeacherAnalytics();
        builder.ConfigurePrivateMedia();
        builder.ConfigureAccounts();
        builder.ConfigureCourses();
        builder.ConfigureCourseReviews();
        builder.ConfigureGovernanceAudit();
        builder.ConfigureLessons();
        builder.ConfigureEnrollments();
        builder.ConfigureSessions();
        builder.ConfigureSessionActivities();
        builder.ConfigureSessionSubmissions();
    }
}
