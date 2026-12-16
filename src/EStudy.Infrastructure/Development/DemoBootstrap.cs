using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Configuration;
using EStudy.Infrastructure.Development.Seeding;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.QuestionBank;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.Retention;
using EStudy.Infrastructure.Retention.Library;
using EStudy.Infrastructure.SelfStudy.Catalog;
using EStudy.Infrastructure.SelfStudy.Profiles;
using EStudy.Infrastructure.SelfStudy.Vocabulary;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Development;

public static class DemoBootstrap
{
    public const string DatabaseName = "EStudyDemo";
    public const string CreatorRole = PortalRoles.CourseCreator;
    internal const string AdminRole = PortalRoles.Administrator;
    internal static readonly Guid Student = Stable("learner-minh-anh");
    internal static readonly Guid Ha = Stable("learner-ngoc-ha");
    internal static readonly Guid Demo = Stable("learner-demo");
    internal static readonly Guid Teacher = Stable("teacher-linh");
    internal static readonly Guid Admin = Stable("admin");
    internal static readonly Guid SentenceCourse = Stable("version-sentence");
    internal static readonly Guid GrammarCourse = Stable("version-grammar");

    public static bool IsTarget(IConfiguration configuration) =>
        IsTarget(configuration.GetConnectionString("StudyDb"));

    private static bool IsTarget(string? connection)
    {
        if (string.IsNullOrWhiteSpace(connection))
            return false;
        var sql = new SqlConnectionStringBuilder(connection);
        if (
            sql.InitialCatalog != DatabaseName
            || !string.IsNullOrEmpty(sql.AttachDBFilename)
            || !string.IsNullOrEmpty(sql.FailoverPartner)
        )
            return false;
        var parts = sql.DataSource.Trim().Split(',');
        var host = parts[0]
            .StartsWith("tcp:", StringComparison.OrdinalIgnoreCase)
            ? parts[0][4..]
            : parts[0];
        return (
                parts.Length == 1
                || (
                    parts.Length == 2
                    && ushort.TryParse(parts[1], out var port)
                    && port > 0
                )
            )
            && (
                host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || host is "127.0.0.1" or "[::1]"
            );
    }

    public static async Task RunAsync(
        IServiceProvider services,
        bool reset,
        CancellationToken ct = default
    )
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        if (
            !services.GetRequiredService<IHostEnvironment>().IsDevelopment()
            || !services
                .GetRequiredService<ApplicationRuntimeOptions>()
                .LocalDemoEnabled
            || !IsTarget(configuration)
        )
            throw new InvalidOperationException(
                $"Local demo requires LocalDemo mode, Development and the local {DatabaseName} SQL database."
            );
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StudyDbContext>();
        if (
            !db.Database.IsSqlServer()
            || !IsTarget(db.Database.GetConnectionString())
        )
            throw new InvalidOperationException(
                "Local demo database target check failed."
            );

        var studentEmail = ReadEmail("StudentEmail");
        var haEmail = ReadEmail("HaEmail");
        var trialEmail = ReadEmail("TrialEmail");
        var teacherEmail = ReadEmail("TeacherEmail");
        var adminEmail = ReadEmail("AdminEmail");
        if (
            new[]
            {
                studentEmail,
                haEmail,
                trialEmail,
                teacherEmail,
                adminEmail,
            }
                .Distinct()
                .Count() != 5
        )
            throw new InvalidOperationException(
                "Configure distinct LocalDemo account emails."
            );
        var users = scope.ServiceProvider.GetRequiredService<
            UserManager<IdentityUser<Guid>>
        >();
        var learnerPassword = await ReadPasswordAsync("LearnerPassword");
        var teacherPassword = await ReadPasswordAsync("TeacherPassword");
        var adminPassword = await ReadPasswordAsync("AdminPassword");

        if (reset)
            await db.Database.EnsureDeletedAsync(ct);
        await db.Database.MigrateAsync(ct);

        var roles = scope.ServiceProvider.GetRequiredService<
            RoleManager<IdentityRole<Guid>>
        >();
        var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            await EnsureRole(roles, CreatorRole, [Permissions.Create]);
            await EnsureRole(
                roles,
                AdminRole,
                [
                    Permissions.AdminAccess,
                    Permissions.Review,
                    Permissions.Approve,
                    Permissions.Publish,
                    Permissions.Unpublish,
                    Permissions.AssignRoles,
                    Permissions.TeacherApplicationReview,
                ]
            );

            await EnsureAccount(Student, studentEmail, "Minh Anh", "Learner");
            await EnsureAccount(Ha, haEmail, "Ngọc Hà", "Learner");
            await EnsureAccount(Demo, trialEmail, "Học viên Demo", "Learner");
            var sponsor = Stable("teacher-sponsor");
            await EnsureAccount(
                sponsor,
                "linh-learner@estudy.test",
                "Linh Nguyễn",
                "Learner"
            );
            await EnsureAccount(
                Teacher,
                teacherEmail,
                "Ms. Linh",
                "Teacher",
                "t_" + Teacher.ToString("N"),
                CreatorRole
            );
            await EnsureAccount(
                Admin,
                adminEmail,
                "Quản trị EStudy",
                "Admin",
                role: AdminRole
            );

            if (
                !await db.Set<TeacherAccountLink>()
                    .AnyAsync(x => x.TeacherId == Teacher, ct)
            )
                db.Set<TeacherAccountLink>().Add(new(sponsor, Teacher, now));
            var profileApplicationId = Stable("application-teacher-linh");
            if (
                !await db.Set<TeacherApplication>()
                    .AnyAsync(row => row.Id == profileApplicationId, ct)
            )
            {
                var profileApplication = TeacherApplication.Submit(
                    profileApplicationId,
                    sponsor,
                    new(
                        "Ms. Linh",
                        "Hướng dẫn tiếng Anh giao tiếp cho người mới bắt đầu.",
                        "Hướng dẫn luyện nói và ngữ pháp trong câu lạc bộ tiếng Anh của trường.",
                        "Hồ sơ mẫu phục vụ trình diễn EStudy.",
                        "Hồ sơ học thuật mẫu ngành Ngôn ngữ Anh."
                    ),
                    Guid.NewGuid(),
                    now
                );
                profileApplication.Approve(
                    Admin,
                    profileApplication.Rev,
                    Guid.NewGuid(),
                    now
                );
                db.Set<TeacherApplication>().Add(profileApplication);
            }
            if (
                !await db.Set<TeacherApplication>()
                    .AnyAsync(x => x.Id == Stable("application-ha"), ct)
            )
                db.Set<TeacherApplication>()
                    .Add(
                        TeacherApplication.Submit(
                            Stable("application-ha"),
                            Ha,
                            new(
                                "Ngọc Hà",
                                "Hồ sơ minh họa của nhóm EStudy.",
                                "Hướng dẫn câu lạc bộ tiếng Anh.",
                                "Muốn xây dựng bài tập giao tiếp A1.",
                                "Chứng chỉ và hồ sơ mẫu."
                            ),
                            Guid.NewGuid(),
                            now
                        )
                    );
            await db.SaveChangesAsync(ct);

            await EnsureCourse(
                "sentence",
                SentenceCourse,
                "Giao tiếp tiếng Anh hằng ngày",
                "Làm quen và chào hỏi",
                "Viết: Xin chào, tôi là Minh.",
                "Hello, I am Minh.",
                true,
                null
            );
            await EnsureCourse(
                "grammar",
                GrammarCourse,
                "Ngữ pháp A1 nền tảng",
                "Động từ to be",
                "Điền câu đầy đủ: She ___ a student.",
                "She is a student.",
                true,
                "grammar"
            );
            await EnsureCourse(
                "review",
                Stable("version-review"),
                "Tiếng Anh tại quán cà phê",
                "Gọi đồ uống",
                "Dịch: Tôi muốn một ly cà phê.",
                "I would like a cup of coffee.",
                false,
                null
            );
            await EnsureCourse(
                "paid-travel",
                Stable("version-paid-travel"),
                "Tiếng Anh khi đi du lịch",
                "Hỏi đường",
                "Dịch: Nhà ga ở đâu?",
                "Where is the station?",
                true,
                "travel"
            );
            await EnsureQuizExplanationDemoAsync(db, now, ct);
            await db.SaveChangesAsync(ct);

            foreach (var learner in new[] { Student, Ha })
                if (
                    !await db.Enrollments.AnyAsync(
                        row =>
                            row.UserId == learner
                            && row.CourseVersionId == SentenceCourse,
                        ct
                    )
                )
                    db.Enrollments.Add(
                        Enrollment.Create(
                            Stable("enroll-" + learner),
                            learner,
                            SentenceCourse,
                            Guid.NewGuid(),
                            now,
                            EnrollmentSource.DemoSeed
                        )
                    );
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }

        await LocalDemoVocabulary.SeedAsync(services, ct);
        await scope
            .ServiceProvider.GetRequiredService<DemoVocabularyLibrarySeed>()
            .SeedAsync(ct);
        var curriculum = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["DemoCurriculum:SentenceVersionId"] =
                        SentenceCourse.ToString(),
                    ["DemoCurriculum:SentenceLessonId"] = Stable(
                            "lesson-sentence"
                        )
                        .ToString(),
                    ["DemoCurriculum:GrammarVersionId"] =
                        GrammarCourse.ToString(),
                    ["DemoCurriculum:GrammarLessonId"] = Stable(
                            "lesson-grammar"
                        )
                        .ToString(),
                }
            )
            .Build();
        await LocalDemoCurriculum.SeedAsync(services, curriculum, ct);

        var catalog =
            scope.ServiceProvider.GetRequiredService<EmbeddedStudyCatalog>();
        var bank =
            scope.ServiceProvider.GetRequiredService<IVocabularyBankCommands>();
        var sessions =
            scope.ServiceProvider.GetRequiredService<StudySessionService>();
        var fixtures =
            scope.ServiceProvider.GetRequiredService<StudyFixtureSeed>();
        var seedMarker = await db.Set<SiteAnnouncementRow>().FindAsync([1], ct);
        if (seedMarker is null)
        {
            await bank.SaveBankAsync(
                Student,
                new(["hello", "shoe", "travel"], [], []),
                ct
            );
            // Run through the same validation, scoring and ledger path as a learner.
            var start = await sessions.StartAsync(
                Ha,
                new("ngu-phap/a1-to-be", "choice", "Study", true, null, null),
                ct
            );
            foreach (
                var item in catalog.Find("ngu-phap/a1-to-be", "choice")!.Items
            )
                await sessions.UpdateAsync(
                    Ha,
                    start.Id,
                    new("answer", item.Id, item.Correct, false, null),
                    ct
                );
            await sessions.UpdateAsync(
                Ha,
                start.Id,
                new("finish", null, null, false, null),
                ct
            );
            db.Set<SiteAnnouncementRow>().Add(new() { Id = 1 });
            await db.SaveChangesAsync(ct);
        }
        await SampleCourseSeed.SeedPolishAsync(
            db,
            catalog,
            fixtures,
            EnsureAccount,
            now,
            ct
        );
        await ManualCourseSeed.SeedManualQaCoursesAsync(
            services,
            scope.ServiceProvider,
            now,
            ct
        );
        await RehearsalSeed.SeedRehearsalAsync(
            db,
            scope.ServiceProvider.GetRequiredService<EmbeddedMaterialCatalog>(),
            now,
            ct
        );
        await scope
            .ServiceProvider.GetRequiredService<LegacyVocabularyBankImport>()
            .ImportAsync(ct);
        Console.WriteLine($"Local demo seeded in {DatabaseName}.");

        string ReadEmail(string key)
        {
            var email = configuration[$"LocalDemo:{key}"]
                ?.Trim()
                .ToLowerInvariant();
            if (
                email is null
                || !email.EndsWith("@estudy.test", StringComparison.Ordinal)
                || !new EmailAddressAttribute().IsValid(email)
            )
                throw new InvalidOperationException(
                    $"Set LocalDemo__{key} to a valid @estudy.test email."
                );
            return email;
        }

        async Task<string> ReadPasswordAsync(string key)
        {
            var password = configuration[$"LocalDemo:{key}"];
            if (password is not { Length: >= 8 and <= 128 })
                throw new InvalidOperationException(
                    $"Set LocalDemo__{key} to a password of 8–128 characters."
                );
            foreach (var validator in users.PasswordValidators)
                Check(await validator.ValidateAsync(users, new(), password));
            return password;
        }

        async Task EnsureAccount(
            Guid id,
            string email,
            string name,
            string kind,
            string? username = null,
            string? role = null,
            ProficiencyLevel level = ProficiencyLevel.A1,
            int minutes = 15
        )
        {
            var password = kind switch
            {
                "Admin" => adminPassword,
                "Teacher" => teacherPassword,
                _ => learnerPassword,
            };
            var user = await users.FindByIdAsync(id.ToString());
            if (user is not null)
            {
                if (user.Email != email)
                {
                    user.Email = email;
                    user.UserName = username ?? email;
                    Check(await users.UpdateAsync(user));
                }
                if (!await users.CheckPasswordAsync(user, password))
                    Check(
                        await users.ResetPasswordAsync(
                            user,
                            await users.GeneratePasswordResetTokenAsync(user),
                            password
                        )
                    );
                return;
            }
            user = new()
            {
                Id = id,
                UserName = username ?? email,
                Email = email,
                EmailConfirmed = true,
                LockoutEnabled = true,
            };
            Check(await users.CreateAsync(user, password));
            var joinedAt = now.AddDays(-45);
            db.AccountStates.Add(
                kind == "Learner"
                    ? AccountState.NewLearner(id, name, joinedAt)
                    : AccountState.NewAcademicStaff(id, name, kind, joinedAt)
            );
            if (kind == "Learner")
            {
                db.Set<LearnerStudyProfileRow>()
                    .Add(
                        LearnerStudyProfileStore.NewLearner(
                            id,
                            name,
                            true,
                            level,
                            minutes
                        )
                    );
                db.LearningProfiles.Add(
                    LearningProfile.Create(
                        id,
                        level,
                        "Giao tiếp",
                        "US",
                        minutes,
                        "Asia/Ho_Chi_Minh",
                        "ShowName",
                        name,
                        Stable("profile-" + id),
                        joinedAt
                    )
                );
            }
            await db.SaveChangesAsync(ct);
            if (role is not null)
                Check(await users.AddToRoleAsync(user, role));
        }

        async Task EnsureCourse(
            string key,
            Guid versionId,
            string title,
            string lessonTitle,
            string prompt,
            string answer,
            bool publish,
            string? topicSlug
        )
        {
            if (
                await db.CourseVersions.AnyAsync(row => row.Id == versionId, ct)
            )
                return;
            var topics = topicSlug is null
                ? []
                : await db
                    .Topics.Where(t => t.Slug == topicSlug)
                    .ToArrayAsync(ct);
            var version = CourseVersion.Create(
                Stable("course-" + key),
                versionId,
                Teacher,
                title,
                ProficiencyLevel.A1,
                Guid.NewGuid(),
                "Bài học tiếng Anh do nhóm EStudy biên soạn.",
                "Luyện các mẫu câu quen thuộc.",
                topics,
                createdAt: now
            );
            var lesson = Stable("lesson-" + key);
            version.AddLesson(
                lesson,
                lessonTitle,
                "Đọc hướng dẫn, sau đó nhập câu tiếng Anh.",
                Guid.NewGuid(),
                null,
                Stable("section-" + key),
                Stable("instruction-" + key)
            );
            version.AddExercise(
                lesson,
                ExerciseType.Typing,
                System.Text.Json.JsonSerializer.Serialize(new { prompt }),
                System.Text.Json.JsonSerializer.Serialize(
                    new { expected = answer }
                ),
                "Đối chiếu mẫu câu tiếng Anh.",
                1,
                true,
                Guid.NewGuid(),
                Stable("block-" + key),
                Stable("exercise-" + key),
                normalizeTypingAnswer: true
            );
            version.SubmitForReview(
                Guid.NewGuid(),
                Stable("review-" + key),
                now
            );
            db.CourseVersions.Add(version);
            if (!publish)
                return;
            version.Approve(Admin, Guid.NewGuid(), now);
            version.Publish(Admin, now, Guid.NewGuid());
            db.Set<PublicationWindow>()
                .Add(
                    PublicationWindow.Open(
                        Stable("publication-" + key),
                        version,
                        Admin,
                        now
                    )
                );
        }
    }

    private static async Task EnsureQuizExplanationDemoAsync(
        StudyDbContext db,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        const string key = "a1-verb-to-be-quiz-review";
        var versionId = Stable("version-" + key);
        if (await db.CourseVersions.AnyAsync(row => row.Id == versionId, ct))
            return;

        var topics = await db
            .Topics.Where(topic => topic.Slug == "grammar")
            .ToArrayAsync(ct);
        var version = CourseVersion.Create(
            Stable("course-" + key),
            versionId,
            Teacher,
            "Ôn động từ to be",
            ProficiencyLevel.A1,
            Guid.NewGuid(),
            "Luyện chọn động từ to be trong câu khẳng định và câu hỏi đơn giản.",
            "Dùng đúng am, is, are theo chủ ngữ và đặt câu hỏi với động từ to be.",
            topics,
            createdAt: now
        );
        var lessonId = Stable("lesson-" + key);
        version.AddLesson(
            lessonId,
            "Dùng am, is, are",
            "Đọc từng tình huống rồi chọn một đáp án. Sau khi nộp, đối chiếu lý do và thử lại nếu cần.",
            Guid.NewGuid(),
            null,
            Stable("section-" + key),
            Stable("instruction-" + key)
        );

        (
            string Prompt,
            string[] Options,
            int CorrectIndex,
            string Explanation
        )[] items =
        [
            (
                "Điền vào chỗ trống trong câu “I ___ ready for class.”",
                ["is", "am", "are", "be"],
                1,
                "Ở hiện tại đơn, chủ ngữ I đi với am trong câu “I am ready for class.”"
            ),
            (
                "Điền vào chỗ trống trong câu “She ___ a student.”",
                ["are", "be", "am", "is"],
                3,
                "She là ngôi thứ ba số ít nên đi với is. Câu đầy đủ là “She is a student.”"
            ),
            (
                "Điền vào chỗ trống trong câu “My friends ___ in the library.”",
                ["are", "is", "be", "am"],
                0,
                "My friends chỉ nhiều người, có thể thay bằng they. Chủ ngữ số nhiều đi với are."
            ),
            (
                "Câu nào có nghĩa “Chúng tôi không đến muộn”?",
                [
                    "We is not late.",
                    "We am not late.",
                    "We are not late.",
                    "We not are late.",
                ],
                2,
                "We đi với are. Trong câu phủ định, đặt not ngay sau are để thành “We are not late.”"
            ),
            (
                "Chọn câu hỏi đúng khi muốn hỏi bạn mình đã sẵn sàng chưa.",
                [
                    "Are you ready?",
                    "Is you ready?",
                    "You are ready.",
                    "Do you are ready?",
                ],
                0,
                "You đi với are. Đưa are lên trước chủ ngữ để hỏi “Are you ready?”"
            ),
        ];
        var questions = new List<QuizQuestion>(items.Length);
        var answers = new List<QuizKey>(items.Length);
        foreach (
            var (item, index) in items.Select(
                (question, index) => (question, index)
            )
        )
        {
            var id = Stable($"{key}-question-{index + 1}");
            db.Set<QuestionBankRow>()
                .Add(
                    new()
                    {
                        Id = id,
                        TeacherId = Teacher,
                        Level = "A1",
                        Prompt = item.Prompt,
                        OptionsJson = JsonSerializer.Serialize(
                            item.Options,
                            EmbeddedStudyCatalog.Json
                        ),
                        CorrectIndex = item.CorrectIndex,
                        Explanation = item.Explanation,
                        UpdatedAt = now,
                        Revision = Guid.NewGuid(),
                    }
                );
            var questionId = id.ToString("N");
            var options = item
                .Options.Select(
                    (text, optionIndex) =>
                        new QuizOption($"{questionId}-{optionIndex}", text)
                )
                .ToArray();
            questions.Add(new(questionId, item.Prompt, options));
            answers.Add(
                new(questionId, options[item.CorrectIndex].Id, item.Explanation)
            );
        }

        version.AddExercise(
            lessonId,
            ExerciseType.Quiz,
            JsonSerializer.Serialize(
                new QuizPrompt("Ôn am, is, are", questions.ToArray()),
                EmbeddedStudyCatalog.Json
            ),
            JsonSerializer.Serialize(
                new QuizRubric(answers.ToArray()),
                EmbeddedStudyCatalog.Json
            ),
            null,
            questions.Count,
            false,
            Guid.NewGuid(),
            Stable("block-" + key),
            Stable("exercise-" + key)
        );
        version.SubmitForReview(Guid.NewGuid(), Stable("review-" + key), now);
        version.Approve(Admin, Guid.NewGuid(), now);
        version.Publish(Admin, now, Guid.NewGuid());
        db.CourseVersions.Add(version);
        db.Set<PublicationWindow>()
            .Add(
                PublicationWindow.Open(
                    Stable("publication-" + key),
                    version,
                    Admin,
                    now
                )
            );
    }

    private static async Task EnsureRole(
        RoleManager<IdentityRole<Guid>> manager,
        string name,
        string[] permissions
    )
    {
        var role = await manager.FindByNameAsync(name);
        if (role is null)
        {
            role = new(name) { Id = Stable("role-" + name) };
            Check(await manager.CreateAsync(role));
        }
        var claims = await manager.GetClaimsAsync(role);
        foreach (
            var permission in permissions.Where(p =>
                !claims.Any(c => c.Type == "permission" && c.Value == p)
            )
        )
            Check(
                await manager.AddClaimAsync(
                    role,
                    new Claim("permission", permission)
                )
            );
    }

    internal static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new UseCaseException(
                400,
                "academic.identity",
                string.Join(
                    " ",
                    result.Errors.Select(error => error.Description)
                )
            );
    }

    internal static Guid Stable(string key) =>
        EStudy.Domain.Common.StableIdentifier.Create(key);
}
