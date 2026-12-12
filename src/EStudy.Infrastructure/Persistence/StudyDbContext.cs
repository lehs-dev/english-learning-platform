using EStudy.Domain.Content;
using EStudy.Infrastructure.AcademicDemo;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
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
    public DbSet<ReviewRequest> ReviewRequests => Set<ReviewRequest>();
    public DbSet<ReviewSubmissionAudit> ReviewSubmissionAudits => Set<ReviewSubmissionAudit>();
    public DbSet<LegacyReviewEvidence> LegacyReviewEvidence => Set<LegacyReviewEvidence>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<ContentBlock> ContentBlocks => Set<ContentBlock>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<AnswerSubmission> AnswerSubmissions => Set<AnswerSubmission>();
    public DbSet<SessionStartRequest> SessionStartRequests => Set<SessionStartRequest>();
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
        builder.Entity<CourseVersionAccessBlock>(b =>
        {
            b.ToTable("CourseVersionAccessBlocks", "content", table =>
            {
                table.HasCheckConstraint("CK_CourseVersionAccessBlocks_Kind", "[Kind] = 'EmergencyTakedown'");
                table.HasCheckConstraint("CK_CourseVersionAccessBlocks_Reason", "LEN([Reason]) BETWEEN 1 AND 1000");
                table.HasCheckConstraint("CK_CourseVersionAccessBlocks_Utc", "DATEPART(TZOFFSET, [BlockedAt]) = 0");
            });
            b.HasKey(block => block.Id);
            b.Property(block => block.Id).ValueGeneratedNever();
            b.HasIndex(block => block.CourseVersionId).IsUnique();
            b.Property(block => block.Kind).HasConversion<string>().HasMaxLength(32);
            b.Property(block => block.Reason).HasMaxLength(1000).IsRequired();
            b.Property(block => block.RequestKey).HasMaxLength(64).IsRequired();
            b.HasOne<CourseVersion>().WithMany().HasForeignKey(block => block.CourseVersionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(block => block.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.ConfigureStudyDays();
        builder.ConfigureDailyPlans();
        builder.ConfigureXpLedger();
        builder.ConfigureAcademicDemo();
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

        builder.Entity<IdentityUser<Guid>>()
            .HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasFilter("[NormalizedEmail] IS NOT NULL");

        builder.Entity<LearningProfile>(b =>
        {
            b.ToTable("LearningProfiles", "identity", t =>
            {
                t.HasCheckConstraint("CK_LearningProfiles_Level", "[Level] IN ('A1','A2','B1','B2','C1','C2')");
                t.HasCheckConstraint("CK_LearningProfiles_Minutes", "[DailyMinutes] BETWEEN 5 AND 180");
                t.HasCheckConstraint("CK_LearningProfiles_Accent", "[Accent] IS NULL OR [Accent] IN ('US','UK')");
                t.HasCheckConstraint("CK_LearningProfiles_DisplayMode", "[LeaderboardDisplayMode] IN ('ShowName','Anonymous')");
            });
            b.HasKey(p => p.UserId);
            b.Property(p => p.UserId).ValueGeneratedNever();
            b.Property(p => p.Level).HasConversion<string>().HasMaxLength(8);
            b.Property(p => p.Goal).HasMaxLength(500).IsRequired();
            b.Property(p => p.Accent).HasMaxLength(32);
            b.Property(p => p.TimeZoneId).HasMaxLength(128).IsRequired();
            b.Property(p => p.LeaderboardDisplayMode).HasMaxLength(16).IsRequired();
            b.Property(p => p.LeaderboardDisplayName).HasMaxLength(40);
            b.Property(p => p.Rev).IsConcurrencyToken();
            b.HasOne<IdentityUser<Guid>>().WithOne().HasForeignKey<LearningProfile>(p => p.UserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<AccountState>(b =>
        {
            b.ToTable("AccountStates", "identity", t =>
            {
                t.HasCheckConstraint("CK_AccountStates_Kind", "[AccountKind] IN ('Learner','Teacher','Admin')");
                t.HasCheckConstraint("CK_AccountStates_Activation", "([ActivationState] = 'Active' AND [ActivatedAt] IS NOT NULL) OR ([ActivationState] = 'PendingActivation' AND [ActivatedAt] IS NULL)");
                t.HasCheckConstraint("CK_AccountStates_Suspension", "[IsSuspended] = 0 OR ([SuspendedAt] IS NOT NULL AND [Reason] IS NOT NULL)");
            });
            b.HasKey(s => s.UserId);
            b.Property(s => s.UserId).ValueGeneratedNever();
            b.Property(s => s.AccountKind).HasMaxLength(16).IsRequired();
            b.Property(s => s.ActivationState).HasMaxLength(24).IsRequired();
            b.Property(s => s.DisplayName).HasMaxLength(40);
            b.Property(s => s.Reason).HasMaxLength(1000);
            b.Property(s => s.Rev).IsConcurrencyToken();
            b.HasOne<IdentityUser<Guid>>().WithOne().HasForeignKey<AccountState>(s => s.UserId).OnDelete(DeleteBehavior.NoAction);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(s => s.SuspendedBy).OnDelete(DeleteBehavior.NoAction);
        });

        // Use Identity's 128-character key limit to stay within SQL Server's clustered key limit.
        builder.Entity<IdentityUserLogin<Guid>>(b =>
        {
            b.Property(login => login.LoginProvider).HasMaxLength(128);
            b.Property(login => login.ProviderKey).HasMaxLength(128);
        });
        builder.Entity<IdentityUserToken<Guid>>(b =>
        {
            b.Property(token => token.LoginProvider).HasMaxLength(128);
            b.Property(token => token.Name).HasMaxLength(128);
        });

        builder.Entity<Topic>(b =>
        {
            b.ToTable("Topics", "content");
            b.HasKey(t => t.Id);
            b.Property(t => t.Id).ValueGeneratedNever();
            b.Property(t => t.Slug).IsRequired().HasMaxLength(160);
            b.Property(t => t.Name).IsRequired().HasMaxLength(160);
            b.HasIndex(t => t.Slug).IsUnique();
            // Seed data must match Topic.Catalogue exactly (same Guids/slugs/names).
            b.HasData(
                new { Id = Guid.Parse("574b9de6-8705-45dc-960b-5a1dc37002e2"), Slug = "grammar", Name = "Grammar" },
                new
                {
                    Id = Guid.Parse("d175a7d4-748d-4498-bdbe-32062fbd1cd1"),
                    Slug = "vocabulary",
                    Name = "Vocabulary"
                },
                new
                {
                    Id = Guid.Parse("318281e2-b1f3-464d-ba12-be2528166eeb"),
                    Slug = "speaking",
                    Name = "Speaking"
                },
                new
                {
                    Id = Guid.Parse("54c48f70-02ba-49c2-b91d-5c09c2fbcecb"),
                    Slug = "listening",
                    Name = "Listening"
                },
                new { Id = Guid.Parse("24b888f2-9264-4885-87f5-d62b65d8d211"), Slug = "reading", Name = "Reading" },
                new { Id = Guid.Parse("fa8a39c3-8913-49f2-bf79-40e33befb347"), Slug = "writing", Name = "Writing" },
                new
                {
                    Id = Guid.Parse("aec8acef-eafd-4dc4-a43a-b2f9057db846"),
                    Slug = "pronunciation",
                    Name = "Pronunciation"
                },
                new { Id = Guid.Parse("48bbe108-0f19-400d-81e6-db22a313c637"), Slug = "travel", Name = "Travel" });
        });
        builder.Entity<CourseVersion>(b =>
        {
            b.ToTable("CourseVersions", "content", t =>
            {
                t.HasCheckConstraint("CK_CourseVersions_Threshold", "[PassThresholdOverride] BETWEEN 0 AND 100");
                t.HasCheckConstraint("CK_CourseVersions_PriceVnd", "[PriceVnd] >= 0");
            });
            b.HasKey(c => c.Id);
            b.Property(c => c.PassThresholdOverride).HasPrecision(9, 6);
            b.HasAlternateKey(c => new { c.CourseId, c.Id });
            b.HasOne<CourseVersion>().WithMany().HasForeignKey(c => new { c.CourseId, c.BasedOnVersionId })
                .HasPrincipalKey(c => new { c.CourseId, c.Id }).OnDelete(DeleteBehavior.Restrict);
            b.Property(c => c.Id).ValueGeneratedNever();
            b.Property(c => c.Title).IsRequired().HasMaxLength(160);
            b.Property(c => c.Level).HasConversion<string>().HasMaxLength(8);
            b.Property(c => c.Summary).HasMaxLength(2000);
            b.Property(c => c.Objective).HasMaxLength(1000);
            b.Property(c => c.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(c => c.ReviewNote).HasMaxLength(2000);
            b.Property(c => c.Revision).IsConcurrencyToken();
            b.HasIndex(c => new { c.CourseId, c.Number }).IsUnique();
            b.HasIndex(c => new { c.Status, c.PublishedAt });
            b.HasIndex(c => c.AuthorId);
            // One cascade path to Lessons only (CourseVersions → Sections →
            // Lessons): the direct CourseVersions → Lessons FK must not
            // cascade, or SQL Server rejects the migration with error 1785
            // (multiple cascade paths). Deletes still reach Lessons through
            // Sections; this FK only keeps the flat Lessons navigation.
            b.HasMany(c => c.Lessons).WithOne().HasForeignKey("CourseVersionId").IsRequired().OnDelete(DeleteBehavior.NoAction);
            b.Navigation(c => c.Lessons).HasField("_lessons").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(c => c.Sections).WithOne().HasForeignKey("CourseVersionId").IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(c => c.Sections).HasField("_sections").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(c => c.Topics).WithMany().UsingEntity<Dictionary<string, object>>(
                "VersionTopics",
                j => j.HasOne<Topic>().WithMany().HasForeignKey("TopicId"),
                j => j.HasOne<CourseVersion>().WithMany().HasForeignKey("CourseVersionId"),
                j => { j.ToTable("VersionTopics", "content"); j.HasKey("CourseVersionId", "TopicId"); });
            b.Navigation(c => c.Topics).HasField("_topics").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(c => c.ReviewRequests).WithOne().HasForeignKey(r => r.CourseVersionId).OnDelete(DeleteBehavior.Restrict);
            b.Navigation(c => c.ReviewRequests).HasField("_reviewRequests").UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Entity<PublicationWindow>(b =>
        {
            b.ToTable("Publications", "content", t =>
            {
                t.HasCheckConstraint("CK_Publications_Time",
                    "[EndedAt] IS NULL OR [PublishedAt] IS NULL OR [EndedAt] >= [PublishedAt]");
                t.HasCheckConstraint("CK_Publications_Provenance",
                    "([Provenance] = 'Tracked' AND [PublisherId] IS NOT NULL AND [PublishedAt] IS NOT NULL) OR " +
                    "([Provenance] = 'LegacyStatus' AND [PublisherId] IS NULL)");
            });
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).ValueGeneratedNever();
            b.Property(p => p.Provenance).HasConversion<string>().HasMaxLength(32);
            b.HasOne<CourseVersion>().WithMany()
                .HasForeignKey(p => new { p.CourseId, p.CourseVersionId })
                .HasPrincipalKey(v => new { v.CourseId, v.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(p => p.PublisherId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(p => p.CourseVersionId).IsUnique();
            b.HasIndex(p => p.CourseId).IsUnique().HasFilter("[EndedAt] IS NULL").HasDatabaseName("UX_Publications_ActiveCourse");
        });
        builder.Entity<ReviewRequest>(b =>
        {
            b.ToTable("ReviewRequests", "content", t =>
            {
                t.HasCheckConstraint("CK_ReviewRequests_Round", "[Round] >= 1");
                t.HasCheckConstraint("CK_ReviewRequests_Decision",
                    "([Status] = 'Open' AND [DecidedAt] IS NULL AND [DecidedBy] IS NULL AND [Reason] IS NULL) OR " +
                    "([Status] = 'Returned' AND [DecidedAt] IS NOT NULL AND [DecidedBy] IS NOT NULL AND [Reason] IS NOT NULL AND LEN([Reason]) > 0) OR " +
                    "([Status] = 'Approved' AND [DecidedAt] IS NOT NULL AND [DecidedBy] IS NOT NULL AND [Reason] IS NULL)");
            });
            b.HasKey(r => r.Id);
            b.Property(r => r.Id).ValueGeneratedNever();
            b.Property(r => r.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(r => r.Reason).HasMaxLength(2000);
            b.Property(r => r.Revision).IsConcurrencyToken();
            b.Property(r => r.AssignmentRevision).IsConcurrencyToken();
            b.HasIndex(r => new { r.CourseVersionId, r.Round }).IsUnique();
            b.HasIndex(r => r.CourseVersionId).IsUnique().HasFilter("[DecidedAt] IS NULL");
            b.HasIndex(r => new { r.Status, r.SubmittedAt, r.Id });
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(r => r.SubmittedBy).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(r => r.DecidedBy).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(r => r.AssignedReviewerId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(r => r.SubmissionAudit).WithOne().HasForeignKey<ReviewSubmissionAudit>(a => a.ReviewRequestId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<LegacyReviewEvidence>(b =>
        {
            b.ToTable("LegacyReviewEvidence", "content");
            b.HasKey(e => e.CourseVersionId);
            b.Property(e => e.CourseVersionId).ValueGeneratedNever();
            b.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(e => e.ReviewNote).HasMaxLength(2000);
            b.HasOne<CourseVersion>().WithOne().HasForeignKey<LegacyReviewEvidence>(e => e.CourseVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<ReviewSubmissionAudit>(b =>
        {
            b.ToTable("ReviewSubmissionAudits", "content");
            b.HasKey(a => a.ReviewRequestId);
            b.Property(a => a.ReviewRequestId).ValueGeneratedNever();
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(a => a.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<GovernanceAuditLog>(b =>
        {
            b.ToTable("AuditLogs", "governance", t =>
                t.HasCheckConstraint("CK_AuditLogs_SafeDetails", "[SafeDetails] IS NULL OR ISJSON([SafeDetails]) = 1"));
            b.HasKey(a => a.Id);
            b.Property(a => a.Id).ValueGeneratedNever();
            b.Property(a => a.Action).HasMaxLength(64);
            b.Property(a => a.TargetType).HasMaxLength(64);
            b.Property(a => a.Outcome).HasMaxLength(64);
            b.Property(a => a.CorrelationId).HasMaxLength(64);
            b.Property(a => a.SafeDetails).HasMaxLength(2000);
            b.HasIndex(a => new { a.OccurredAt, a.Id });
            b.HasIndex(a => new { a.TargetType, a.TargetId, a.OccurredAt });
            b.HasIndex(a => new { a.ActorId, a.OccurredAt });
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(a => a.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Section>(b =>
        {
            b.ToTable("Sections", "content", t => t.HasCheckConstraint("CK_Sections_Position", "[Position] >= 1"));
            b.HasKey(s => s.Id);
            b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.Title).HasMaxLength(160).IsRequired();
            b.Property(s => s.Objective).HasMaxLength(1000);
            b.Property(s => s.IsDefault).IsRequired();
            b.HasIndex("CourseVersionId", nameof(Section.Position)).IsUnique();
            b.HasIndex("CourseVersionId", nameof(Section.LogicalId)).IsUnique().HasFilter("[LogicalId] IS NOT NULL");
            b.HasMany(s => s.Lessons).WithOne().HasForeignKey(l => l.SectionId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(s => s.Lessons).HasField("_lessons").UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Entity<Lesson>(b =>
        {
            b.ToTable("Lessons", "content", t => { t.HasCheckConstraint("CK_Lessons_Position", "[Position] >= 1"); t.HasCheckConstraint("CK_Lessons_Threshold", "[PassThresholdOverride] BETWEEN 0 AND 100"); });
            b.Property(l => l.PassThresholdOverride).HasPrecision(9, 6);
            b.HasKey(l => l.Id);
            b.Property(l => l.Id).ValueGeneratedNever();
            b.Property(l => l.Title).HasMaxLength(160).IsRequired();
            b.HasIndex(nameof(Lesson.SectionId), nameof(Lesson.Position)).IsUnique();
            b.HasIndex("CourseVersionId", nameof(Lesson.LogicalId)).IsUnique().HasFilter("[LogicalId] IS NOT NULL");
            // Alternate key so Sessions can reference the (version, lesson)
            // pair the design pins, not just the lesson id.
            b.HasAlternateKey("CourseVersionId", nameof(Lesson.Id));
            // A lesson is an ordered list of blocks; the legacy single
            // Instruction column was replaced by instruction blocks (UC-20).
            b.HasMany(l => l.Blocks).WithOne().HasForeignKey(x => x.LessonId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(l => l.Blocks).HasField("_blocks").UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Entity<ContentBlock>(b =>
        {
            b.ToTable("ContentBlocks", "content", t =>
            {
                t.HasCheckConstraint("CK_ContentBlocks_Position", "[Position] >= 1");
                t.HasCheckConstraint("CK_ContentBlocks_Acknowledgment", "[RequiresAcknowledgment] = 0 OR [Type] = 'Instruction'");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.Payload).IsRequired();
            b.Property(x => x.SchemaVersion).HasMaxLength(32).IsRequired();
            b.HasIndex(nameof(ContentBlock.LessonId), nameof(ContentBlock.Position)).IsUnique();
            // One exercise per block at most (instruction blocks have none);
            // the Exercise row is the dependent and cascades with its block.
            b.HasOne(x => x.Exercise).WithOne().HasForeignKey<Exercise>(e => e.BlockId).OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Exercise);
        });
        builder.Entity<Exercise>(b =>
        {
            b.ToTable("Exercises", "content", t => t.HasCheckConstraint("CK_Exercises_MaxPoints", "[MaxPoints] BETWEEN 1 AND 100"));
            b.HasKey(e => e.Id);
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.EvaluatorVersion).HasMaxLength(32).IsRequired();
            b.Property(e => e.AnswerJson).IsRequired();
            b.Property(e => e.Feedback).HasMaxLength(2000);
            b.Property(e => e.Hint).HasMaxLength(2000);
            b.Property(e => e.Required).IsRequired();
            b.Property(e => e.MaxPoints).IsRequired();
            b.HasIndex(e => e.BlockId).IsUnique();
        });
        // PR #3 dictionary: learning.Enrollments, UQ UserId+CourseVersionId.
        // FKs to the version and the Identity user match the target design.
        // Alternate key (Id, CourseVersionId) lets Sessions reference the
        // pinned version; CHECK pins Status to the three known values.
        builder.Entity<Enrollment>(b =>
        {
            b.ToTable("Enrollments", "learning", t => t.HasCheckConstraint("CK_Enrollments_Status", "[Status] IN ('Active', 'Withdrawn', 'Completed')"));
            b.HasKey(e => e.Id);
            b.HasAlternateKey(e => new { e.Id, e.CourseVersionId });
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(e => e.Revision).IsConcurrencyToken();
            b.HasOne<CourseVersion>().WithMany().HasForeignKey(e => e.CourseVersionId).OnDelete(DeleteBehavior.Restrict);
            b.Property(e => e.Source).HasConversion<string>().HasMaxLength(24);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(e => new { e.UserId, e.CourseVersionId }).IsUnique();
            b.HasIndex(e => new { e.UserId, e.Status, e.EnrolledAt });
        });
        // PR #3 dictionary: learning.Sessions. ScorePolicyId is deferred:
        // ops.PolicyVersions does not exist yet, so no policy FK is mapped
        // in this migration; the pinned threshold + source carry the policy
        // decision until then.
        builder.Entity<Session>(b =>
        {
            b.ToTable("Sessions", "learning", t =>
            {
                t.HasCheckConstraint("CK_Sessions_Cursor", "[Cursor] >= 0");
                t.HasCheckConstraint("CK_Sessions_Status", "[Status] IN ('Active', 'Paused', 'Completed', 'Abandoned')");
                t.HasCheckConstraint("CK_Sessions_Threshold", "[EffectivePassThreshold] >= 0 AND [EffectivePassThreshold] <= 100");
                t.HasCheckConstraint("CK_Sessions_ThresholdSource", "[ThresholdSource] IN ('Global', 'Course', 'Lesson')");
            });
            b.HasKey(s => s.Id);
            b.Property(s => s.EffectivePassThreshold).HasPrecision(9, 6);
            b.HasOne<ScoringPolicyVersion>().WithMany().HasForeignKey(s => s.ScorePolicyId).OnDelete(DeleteBehavior.Restrict);
            b.HasAlternateKey(s => new { s.Id, s.CourseVersionId, s.LessonId });
            b.HasAlternateKey(s => new { s.Id, s.EnrollmentId, s.LessonId });
            b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.Mode).HasConversion<string>().HasMaxLength(16);
            b.Property(s => s.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(s => s.ThresholdSource).HasConversion<string>().HasMaxLength(16);
            b.Property(s => s.LessonTitle).IsRequired().HasMaxLength(160);
            b.Property(s => s.LessonInstruction).IsRequired().HasMaxLength(4000);
            b.Property(s => s.AttemptSelection).HasMaxLength(32);
            b.HasMany(s => s.Activities).WithOne().HasForeignKey(a => a.SessionId).OnDelete(DeleteBehavior.Restrict);
            b.Navigation(s => s.Activities).HasField("_activities").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(s => s.AnswerSubmissions).WithOne().HasForeignKey(a => a.SessionId).OnDelete(DeleteBehavior.Restrict);
            b.Navigation(s => s.AnswerSubmissions).HasField("_answerSubmissions").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(s => s.Assistance).WithOne().HasForeignKey(a => a.SessionId).OnDelete(DeleteBehavior.Restrict);
            b.Navigation(s => s.Assistance).HasField("_assistance").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.Ignore(s => s.IsPerfect);
            b.HasOne(s => s.Completion).WithOne().HasForeignKey<SessionCompletion>(c => c.SessionId).OnDelete(DeleteBehavior.Restrict);
            b.Property(s => s.StartRequestKey).IsRequired().HasMaxLength(64);
            b.Property(s => s.StartPayloadHash).IsRequired().HasMaxLength(64);
            b.Property(s => s.Revision).IsConcurrencyToken();
            b.HasOne<Enrollment>().WithMany().HasForeignKey(s => new { s.EnrollmentId, s.CourseVersionId }).HasPrincipalKey(e => new { e.Id, e.CourseVersionId }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Lesson>().WithMany().HasForeignKey(s => new { s.CourseVersionId, s.LessonId }).HasPrincipalKey("CourseVersionId", nameof(Lesson.Id)).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(s => new { s.EnrollmentId, s.StartRequestKey }).IsUnique();
            b.HasIndex(s => new { s.EnrollmentId, s.LessonId }).IsUnique().HasFilter("[EndedAt] IS NULL");
            b.HasIndex(s => new { s.Status, s.LastActivityAt, s.Id });
            b.HasIndex(s => new { s.EnrollmentId, s.LessonId, s.Status, s.UpdatedAt, s.Id });
        });

        builder.Entity<SessionActivity>(b =>
        {
            b.ToTable("SessionActivities", "learning", t =>
            {
                t.HasCheckConstraint("CK_SessionActivities_Position", "[Position] >= 1");
                t.HasCheckConstraint("CK_SessionActivities_Type", "[Type] IN ('Instruction', 'Exercise')");
                t.HasCheckConstraint("CK_SessionActivities_Hint", "[Hint] IS NULL OR [Type] = 'Exercise'");
                t.HasCheckConstraint("CK_SessionActivities_Exercise",
                    "([Type] = 'Instruction' AND [ExerciseId] IS NULL AND [EvaluatorVersion] IS NULL AND [AnswerJson] IS NULL AND [Feedback] IS NULL AND [Required] = 0 AND [MaxPoints] = 0) OR " +
                    "([Type] = 'Exercise' AND [ExerciseId] IS NOT NULL AND [EvaluatorVersion] IS NOT NULL AND [AnswerJson] IS NOT NULL AND [MaxPoints] BETWEEN 1 AND 100)");
                t.HasCheckConstraint("CK_SessionActivities_Acknowledgment",
                    "([RequiresAcknowledgment] = 0 OR [Type] = 'Instruction') AND " +
                    "(([AcknowledgedAt] IS NULL AND [AcknowledgmentKey] IS NULL AND [AcknowledgmentExpectedRevision] IS NULL) OR " +
                    "([RequiresAcknowledgment] = 1 AND [AcknowledgedAt] IS NOT NULL AND [AcknowledgmentKey] IS NOT NULL AND [AcknowledgmentExpectedRevision] IS NOT NULL))");
            });
            b.HasKey(a => new { a.SessionId, a.BlockId });
            b.HasIndex(a => new { a.SessionId, a.Position }).IsUnique();
            b.HasIndex(a => new { a.SessionId, a.ExerciseId }).IsUnique().HasFilter("[ExerciseId] IS NOT NULL");
            b.Property(a => a.Type).HasConversion<string>().HasMaxLength(32);
            b.Property(a => a.Payload).IsRequired();
            b.Property(a => a.SchemaVersion).IsRequired().HasMaxLength(32);
            b.Property(a => a.EvaluatorVersion).HasMaxLength(32);
            b.Property(a => a.Feedback).HasMaxLength(2000);
            b.Property(a => a.Hint).HasMaxLength(2000);
            b.Property(a => a.AcknowledgmentKey).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2");
            b.HasIndex(a => new { a.SessionId, a.AcknowledgmentKey }).IsUnique()
                .HasFilter("[AcknowledgmentKey] IS NOT NULL").HasDatabaseName("UX_SessionActivities_AcknowledgmentKey");
        });
        builder.Entity<SessionAssistance>(b =>
        {
            b.ToTable("SessionAssistance", "learning", t =>
                t.HasCheckConstraint("CK_SessionAssistance_Kind", "[Kind] IN ('Hint', 'Reveal')"));
            b.HasKey(a => new { a.SessionId, a.ExerciseId, a.Kind });
            b.Property(a => a.Kind).HasConversion<string>().HasMaxLength(16);
            b.Property(a => a.RequestKey).HasMaxLength(64).IsRequired().UseCollation("Latin1_General_100_BIN2");
            b.HasIndex(a => new { a.SessionId, a.RequestKey }).IsUnique().HasDatabaseName("UX_SessionAssistance_RequestKey");
            b.HasOne<SessionActivity>().WithMany().HasForeignKey(a => new { a.SessionId, a.BlockId }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<SessionCompletion>(b =>
        {
            b.ToTable("SessionCompletions", "learning", t => t.HasCheckConstraint("CK_SessionCompletions_Score",
                "[EarnedPoints] BETWEEN 0 AND [MaxPoints] AND " +
                "(([MaxPoints] = 0 AND [ScorePercent] IS NULL AND [Passed] IS NULL) OR " +
                "([MaxPoints] > 0 AND [ScorePercent] IS NOT NULL AND [ScorePercent] BETWEEN 0 AND 100))"));
            b.HasKey(c => c.SessionId);
            b.Property(c => c.SessionId).ValueGeneratedNever();
            b.Property(c => c.RequestKey).HasMaxLength(64).IsRequired();
            b.Property(c => c.EarnedPoints).HasPrecision(18, 0);
            b.Property(c => c.MaxPoints).HasPrecision(18, 0);
            b.Property(c => c.ScorePercent).HasPrecision(9, 6);
        });
        builder.Entity<AnswerSubmission>(b =>
        {
            b.ToTable("AnswerSubmissions", "learning", t =>
            {
                t.HasCheckConstraint("CK_AnswerSubmissions_Attempt", "[AttemptNumber] >= 1");
                t.HasCheckConstraint("CK_AnswerSubmissions_Points", "[MaxPoints] BETWEEN 1 AND 100 AND " +
                    "(([IsCorrect] = 1 AND [Revealed] = 0 AND [EarnedPoints] = [MaxPoints]) OR " +
                    "(([IsCorrect] = 0 OR [Revealed] = 1) AND [EarnedPoints] = 0) OR " +
                    "([EvaluatorVersion] = 'quiz/1' AND [IsCorrect] = 0 AND [Revealed] = 0 AND [EarnedPoints] > 0 AND [EarnedPoints] < [MaxPoints]))");
            });
            b.HasKey(a => a.Id);
            b.Property(a => a.Id).ValueGeneratedNever();
            b.Property(a => a.RequestKey).HasMaxLength(64).IsRequired().UseCollation("Latin1_General_100_BIN2");
            b.Property(a => a.PayloadHash).HasMaxLength(64).IsRequired();
            b.Property(a => a.EvaluatorVersion).HasMaxLength(32).IsRequired();
            b.Property(a => a.ResponseJson).IsRequired();
            b.Property(a => a.Feedback).HasMaxLength(2000);
            b.HasOne<SessionActivity>().WithMany().HasForeignKey(a => new { a.SessionId, a.BlockId }).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(a => new { a.SessionId, a.RequestKey }).IsUnique().HasDatabaseName("UX_AnswerSubmissions_Session_Key");
            b.HasIndex(a => new { a.SessionId, a.ExerciseId, a.AttemptNumber }).IsUnique().HasDatabaseName("UX_AnswerSubmissions_Session_Exercise_Attempt");
        });
        // PR #12 item 1: one recorded answer per (enrollment, request key).
        builder.Entity<SessionStartRequest>(b =>
        {
            b.ToTable("SessionStartRequests", "learning");
            b.HasKey(r => r.Id);
            b.Property(r => r.Id).ValueGeneratedNever();
            b.Property(r => r.RequestKey).IsRequired().HasMaxLength(64);
            b.Property(r => r.PayloadHash).IsRequired().HasMaxLength(64);
            b.HasOne<Enrollment>().WithMany().HasForeignKey(r => r.EnrollmentId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Session>().WithMany().HasForeignKey(r => r.SessionId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(r => new { r.EnrollmentId, r.RequestKey }).IsUnique();
        });
    }
}
