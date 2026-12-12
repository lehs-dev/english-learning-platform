using System.Text.Json;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Domain.Engagement;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

internal static class SampleCourseSeed
{
    internal static readonly SampleCourse[] Courses =
    [
        new(
            "first-steps",
            "Bước đầu giao tiếp tiếng Anh",
            ProficiencyLevel.A1,
            0,
            PublicationStatus.Published,
            ["lo-trinh-a1/bai-2", "gia-dinh", "giao-tiep-hang-ngay", "nha-cua"]
        ),
        new(
            "school",
            "Tiếng Anh ở trường và ở nhà",
            ProficiencyLevel.A1,
            1,
            PublicationStatus.Published,
            ["truong-hoc", "lo-trinh-a1/bai-1", "nha-cua", "gia-dinh"]
        ),
        new(
            "out-and-about",
            "Mua sắm và ăn uống",
            ProficiencyLevel.A1,
            2,
            PublicationStatus.Published,
            ["an-uong", "mua-sam", "giao-tiep-hang-ngay", "lo-trinh-a1/bai-2"]
        ),
        new(
            "travel",
            "Tiếng Anh khi đi du lịch",
            ProficiencyLevel.A2,
            0,
            PublicationStatus.Published,
            ["du-lich", "di-lai", "lo-trinh-a2/bai-3", "ban-be"]
        ),
        new(
            "daily-routine",
            "Thói quen và kế hoạch trong tuần",
            ProficiencyLevel.A2,
            3,
            PublicationStatus.Published,
            [
                "lo-trinh-a2/bai-1",
                "lo-trinh-a2/bai-2",
                "lo-trinh-a2/bai-3",
                "so-thich",
            ]
        ),
        new(
            "work",
            "Giao tiếp trong môi trường làm việc",
            ProficiencyLevel.B1,
            4,
            PublicationStatus.Published,
            ["email-cong-viec", "hop-hanh", "thuyet-trinh", "kinh-doanh"]
        ),
        new(
            "interviews",
            "Phỏng vấn và chăm sóc khách hàng",
            ProficiencyLevel.B1,
            1,
            PublicationStatus.Published,
            ["phong-van", "dich-vu-khach-hang", "cong-nghe", "hop-hanh"]
        ),
        new(
            "discussion",
            "Trình bày quan điểm và đặt giả định",
            ProficiencyLevel.B2,
            2,
            PublicationStatus.Published,
            [
                "lo-trinh-b2/bai-1",
                "lo-trinh-b2/bai-2",
                "lo-trinh-b1/bai-2",
                "thuyet-trinh",
            ]
        ),
        new(
            "health",
            "Hỏi thăm sức khỏe và đặt lịch hẹn",
            ProficiencyLevel.A2,
            3,
            PublicationStatus.InReview,
            ["suc-khoe", "ban-be", "lo-trinh-a2/bai-3", "di-lai"]
        ),
        new(
            "service",
            "Tiếng Anh cho nhóm hỗ trợ kỹ thuật",
            ProficiencyLevel.B1,
            4,
            PublicationStatus.InReview,
            ["cong-nghe", "dich-vu-khach-hang", "email-cong-viec", "hop-hanh"]
        ),
        new(
            "small-talk",
            "Nói chuyện hằng ngày",
            ProficiencyLevel.A1,
            0,
            PublicationStatus.Draft,
            [
                "thoi-tiet",
                "gia-dinh",
                "giao-tiep-hang-ngay",
                "lo-trinh-a1/bai-3",
            ]
        ),
        new(
            "advanced",
            "Diễn đạt sắc thái trong tiếng Anh",
            ProficiencyLevel.C1,
            4,
            PublicationStatus.Draft,
            [
                "lo-trinh-c1/bai-1",
                "lo-trinh-c1/bai-2",
                "lo-trinh-b2/bai-2",
                "lo-trinh-c2/bai-1",
            ]
        ),
    ];

    internal static async Task SeedPolishAsync(
        StudyDbContext db,
        AcademicCatalog catalog,
        StudyFixtures fixtures,
        Func<
            Guid,
            string,
            string,
            string,
            string?,
            string?,
            ProficiencyLevel,
            int,
            Task
        > ensureAccount,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var pathId = AcademicBootstrap.Stable("polish-curriculum-version");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync(
            """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'EStudy:AcademicPolishSeed', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51071, 'Could not lock the academic fixture.', 1;
            """,
            ct
        );
        if (
            await db.Set<CurriculumVersion>()
                .AnyAsync(row => row.Id == pathId, ct)
        )
            return;

        string[] names =
        [
            "Phương Thảo",
            "Quang Minh",
            "Gia Hân",
            "Tuấn Kiệt",
            "Hà My",
            "Thanh Phúc",
            "Đức Huy",
            "Hoàng Yến",
            "Khánh Linh",
            "Hải Đăng",
            "Bảo Trâm",
            "Anh Khoa",
            "Như Ý",
            "Ngọc Mai",
            "Trung Hiếu",
            "Thu Trang",
            "Lê An",
            "Lan Chi",
            "Quốc Bảo",
            "Hồng Nhung",
            "Thiên Kim",
            "Duy Khánh",
            "Yến Nhi",
            "Trúc Ly",
            "Nam Phong",
            "Thùy Dương",
        ];
        ProficiencyLevel[] levels =
        [
            ProficiencyLevel.A1,
            ProficiencyLevel.A2,
            ProficiencyLevel.B1,
            ProficiencyLevel.A2,
            ProficiencyLevel.B2,
            ProficiencyLevel.C1,
            ProficiencyLevel.A1,
            ProficiencyLevel.C2,
            ProficiencyLevel.B1,
        ];
        int[] minutes = [10, 15, 30, 45];
        var learners = names
            .Select(
                (name, i) =>
                    (
                        Id: AcademicBootstrap.Stable($"polish-learner-{i + 1}"),
                        Name: name,
                        Level: levels[i % levels.Length]
                    )
            )
            .ToArray();
        for (var i = 0; i < learners.Length; i++)
        {
            var learner = learners[i];
            await ensureAccount(
                learner.Id,
                $"learner{i + 1:00}@estudy.test",
                learner.Name,
                "Learner",
                null,
                null,
                learner.Level,
                minutes[i % minutes.Length]
            );
        }
        string[] teacherNames = ["Ms. Thảo", "Mr. Minh", "Ms. Hân", "Mr. Kiệt"];
        var teachers = new[] { AcademicBootstrap.Teacher }
            .Concat(
                teacherNames.Select(
                    (_, i) =>
                        AcademicBootstrap.Stable($"polish-teacher-{i + 2}")
                )
            )
            .ToArray();
        for (var i = 0; i < teacherNames.Length; i++)
        {
            var teacher = teachers[i + 1];
            await ensureAccount(
                teacher,
                $"teacher{i + 2}@estudy.test",
                teacherNames[i],
                "Teacher",
                "t_" + teacher.ToString("N"),
                AcademicBootstrap.CreatorRole,
                ProficiencyLevel.A1,
                15
            );
        }
        await ensureAccount(
            AcademicBootstrap.Stable("polish-admin-review"),
            "admin-review@estudy.test",
            "Mai · Duyệt nội dung",
            "Admin",
            null,
            AcademicBootstrap.AdminRole,
            ProficiencyLevel.A1,
            15
        );
        await ensureAccount(
            AcademicBootstrap.Stable("polish-admin-support"),
            "admin-support@estudy.test",
            "Khôi · Hỗ trợ học viên",
            "Admin",
            null,
            AcademicBootstrap.AdminRole,
            ProficiencyLevel.A1,
            15
        );

        var born = now.AddDays(-36);
        for (var i = 0; i < 7; i++)
        {
            var learner = learners[i];
            var application = TeacherApplication.Submit(
                AcademicBootstrap.Stable($"polish-application-{i}"),
                learner.Id,
                new(
                    learner.Name,
                    "Thành viên câu lạc bộ tiếng Anh EStudy.",
                    "Tổ chức các buổi luyện nói theo nhóm nhỏ.",
                    "Soạn các tình huống giao tiếp để học viên luyện sau giờ học.",
                    "Hồ sơ và giáo án minh họa do nhóm EStudy biên soạn."
                ),
                AcademicBootstrap.Stable($"polish-application-submitted-{i}"),
                born.AddDays(i)
            );
            if (i < teacherNames.Length)
            {
                application.Approve(
                    AcademicBootstrap.Admin,
                    application.Rev,
                    AcademicBootstrap.Stable(
                        $"polish-application-decision-{i}"
                    ),
                    born.AddDays(i + 2)
                );
                db.Set<TeacherAccountLink>()
                    .Add(
                        new(
                            learner.Id,
                            teachers[i + 1],
                            application.DecidedAt!.Value
                        )
                    );
            }
            if (i == 4)
                application.Reject(
                    AcademicBootstrap.Admin,
                    application.Rev,
                    AcademicBootstrap.Stable(
                        $"polish-application-decision-{i}"
                    ),
                    "Cần bổ sung giáo án mẫu và mục tiêu của từng buổi học.",
                    born.AddDays(i + 2)
                );
            db.Set<TeacherApplication>().Add(application);
        }

        var published = new List<CourseVersion>();
        foreach (var sample in Courses)
        {
            var key = "polish-course-" + sample.Key;
            var version = CourseVersion.Create(
                AcademicBootstrap.Stable(key),
                AcademicBootstrap.Stable(key + "-v1"),
                teachers[sample.TeacherIndex],
                sample.Title,
                sample.Level,
                AcademicBootstrap.Stable(key + "-draft"),
                $"Câu tiếng Anh và tình huống luyện tập dành cho trình độ {sample.Level}.",
                "Viết câu phù hợp với tình huống và so sánh với mẫu.",
                createdAt: born
            );
            foreach (var source in sample.Sources)
            {
                var activity = catalog.Find(
                    "go-cau/"
                        + (source.Contains('/') ? source : source + "/bai-1"),
                    "translate"
                )!;
                var lessonKey = key + "-" + source;
                var lesson = AcademicBootstrap.Stable(lessonKey);
                version.AddLesson(
                    lesson,
                    activity.Title.Replace(" · Bài 1", ""),
                    "Đọc tình huống rồi viết câu bằng tiếng Anh.",
                    AcademicBootstrap.Stable(lessonKey + "-add"),
                    null,
                    AcademicBootstrap.Stable(key + "-section"),
                    AcademicBootstrap.Stable(lessonKey + "-instruction")
                );
                foreach (var item in activity.Items)
                    version.AddExercise(
                        lesson,
                        ExerciseType.Typing,
                        JsonSerializer.Serialize(new { prompt = item.Prompt }),
                        JsonSerializer.Serialize(
                            new { expected = item.Accepted![0] }
                        ),
                        "Đối chiếu với câu tiếng Anh mẫu.",
                        1,
                        true,
                        AcademicBootstrap.Stable(lessonKey + "-rev-" + item.Id),
                        AcademicBootstrap.Stable(
                            lessonKey + "-block-" + item.Id
                        ),
                        AcademicBootstrap.Stable(
                            lessonKey + "-exercise-" + item.Id
                        )
                    );
            }
            db.CourseVersions.Add(version);
            if (sample.Status != PublicationStatus.Draft)
                version.SubmitForReview(
                    AcademicBootstrap.Stable(key + "-submit"),
                    AcademicBootstrap.Stable(key + "-review"),
                    born
                );
            if (sample.Status == PublicationStatus.Published)
            {
                version.Approve(
                    AcademicBootstrap.Admin,
                    AcademicBootstrap.Stable(key + "-approve"),
                    born.AddHours(1)
                );
                version.Publish(
                    AcademicBootstrap.Admin,
                    born.AddHours(2),
                    AcademicBootstrap.Stable(key + "-publish")
                );
                db.Set<PublicationWindow>()
                    .Add(
                        PublicationWindow.Open(
                            AcademicBootstrap.Stable(key + "-publication"),
                            version,
                            AcademicBootstrap.Admin,
                            born.AddHours(2)
                        )
                    );
                published.Add(version);
            }
        }
        await db.SaveChangesAsync(ct);

        var practiceOptions = catalog
            .Activities.Where(a =>
                a.Module == "Typing" && a.Mode == "translate" && a.Level != "—"
            )
            .ToArray();
        for (var i = 0; i < learners.Length; i++)
        {
            var learner = learners[i];
            var candidates = published
                .OrderBy(course =>
                    Math.Abs((int)course.Level - (int)learner.Level)
                )
                .ThenBy(course => published.IndexOf(course))
                .Take(3)
                .ToArray();
            var assignedAt = now.AddDays(-29 + i % 15);
            for (var j = 0; j < 2; j++)
            {
                var course = candidates[(i + j) % candidates.Length];
                var key = $"polish-enrollment-{i}-{j}";
                var enrollment = Enrollment.Create(
                    AcademicBootstrap.Stable(key),
                    learner.Id,
                    course.Id,
                    AcademicBootstrap.Stable(key + "-rev"),
                    assignedAt.AddDays(-1),
                    EnrollmentSource.DemoSeed
                );
                db.Enrollments.Add(enrollment);
                if (i < 25 && (i != 24 || j == 0))
                {
                    var choices = practiceOptions
                        .Where(a => a.Level == course.Level.ToString())
                        .ToArray();
                    var activity = choices[(i + j) % choices.Length];
                    if ((i + j) % 5 != 2 && ((i + j) % 5 != 4 || i % 2 != 0))
                        await fixtures.SeedPracticeAsync(
                            learner.Id,
                            AcademicBootstrap.Stable(key + "-practice"),
                            activity,
                            assignedAt.AddDays((i + j) % 5 == 1 ? 8 : 3),
                            4 + i % 6,
                            i % 4,
                            (i + j) % 5 != 4,
                            ct
                        );
                }
                if ((i + j) % 3 != 2)
                    StageCourseSession(
                        db,
                        course,
                        enrollment,
                        key,
                        assignedAt.AddDays(j + 1),
                        i + j
                    );
            }
            await fixtures.SeedStudyBankAsync(learner.Id, now, i, ct);
            var optional = catalog
                .Activities.Where(a =>
                    a.Level == learner.Level.ToString()
                    && a.Mode is "choice" or "comprehension" or "dictation"
                    && a.Items.Length > 1
                )
                .ToArray();
            foreach (
                var (activity, index) in optional
                    .Take(i % 4)
                    .Select((activity, index) => (activity, index))
            )
                await fixtures.SeedPracticeAsync(
                    learner.Id,
                    AcademicBootstrap.Stable($"polish-practice-{i}-{index}"),
                    activity,
                    now.AddDays(-index - i % 6).AddMinutes(-20),
                    3 + i % 7,
                    i % 3,
                    true,
                    ct
                );
        }
        await db.SaveChangesAsync(ct);

        var featured = new (
            string Id,
            string Mode,
            int Days,
            int Minutes,
            int Wrong
        )[]
        {
            ("go-cau/lo-trinh-a1/bai-2", "translate", 0, 6, 0),
            ("ngu-phap/a1-articles", "choice", 1, 4, 1),
            (
                "luyen-dich-thuat/bai-doc/a-day-in-the-city",
                "comprehension",
                2,
                8,
                0
            ),
            ("video/at-the-cafe-estudy", "dictation", 3, 7, 2),
            ("phat-am/e", "imitate", 5, 3, 0),
            ("go-cau/gia-dinh/bai-1", "translate", 6, 5, 1),
            ("go-cau/nha-cua/bai-1", "translate", 19, 5, 1),
            ("ngu-phap/a1-plural-nouns", "choice", 29, 4, 0),
        };
        foreach (var lesson in featured)
            await fixtures.SeedPracticeAsync(
                AcademicBootstrap.Student,
                AcademicBootstrap.Stable("polish-featured-" + lesson.Id),
                catalog.Find(lesson.Id, lesson.Mode)!,
                now.AddDays(-lesson.Days),
                lesson.Minutes,
                lesson.Wrong,
                true,
                ct
            );
        await fixtures.SeedStudyBankAsync(
            AcademicBootstrap.Student,
            now,
            0,
            ct
        );

        var group = await db.Set<VocabularyGroupRow>()
            .SingleAsync(
                row =>
                    row.Title == "Trong lớp học"
                    && row.Level == ProficiencyLevel.A1,
                ct
            );
        var path = CurriculumVersion.CreateDraft(
            pathId,
            AcademicBootstrap.Stable("polish-curriculum"),
            1,
            "Tiếng Anh trong lớp học",
            ProficiencyLevel.A1
        );
        var chapter = AcademicBootstrap.Stable(
            "polish-curriculum-vocab-chapter"
        );
        var itemId = AcademicBootstrap.Stable("polish-curriculum-vocab-item");
        path.AddChapter(chapter, chapter, "Từ vựng lớp học");
        path.AddItem(
            chapter,
            itemId,
            itemId,
            CurriculumResource.VocabularyGroup(group.CollectionId, group.Id)
        );
        path.Publish(born);
        db.Set<CurriculumVersion>().Add(path);
        if (
            !await db.Set<LearnerPathSelection>()
                .AnyAsync(
                    row =>
                        row.LearnerId == AcademicBootstrap.Demo
                        && row.EndedAt == null,
                    ct
                )
        )
        {
            db.Set<LearnerPathSelection>()
                .Add(
                    LearnerPathSelection.Select(
                        AcademicBootstrap.Stable(
                            "polish-curriculum-demo-selection"
                        ),
                        AcademicBootstrap.Demo,
                        path,
                        now.AddDays(-6)
                    )
                );
            await db.SaveChangesAsync(ct);
            await fixtures.SeedCurriculumVocabularyAsync(
                AcademicBootstrap.Demo,
                group.Id,
                AcademicBootstrap.Stable("polish-curriculum-demo-vocab"),
                now.AddDays(-4),
                ct
            );
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static void StageCourseSession(
        StudyDbContext db,
        CourseVersion course,
        Enrollment enrollment,
        string key,
        DateTimeOffset at,
        int variant
    )
    {
        var lesson = course.Lessons[variant % course.Lessons.Count];
        var session = Session.CreateFromLesson(
            AcademicBootstrap.Stable(key + "-session"),
            enrollment.Id,
            course,
            lesson,
            SessionMode.Study,
            "start",
            "academic-fixture",
            ScoringPolicyVersion.DefaultThreshold,
            ThresholdSource.Global,
            AcademicBootstrap.Stable(key + "-started"),
            at.AddMinutes(-4)
        );
        var exercises = lesson
            .Blocks.Where(block => block.Exercise is not null)
            .Select(block => block.Exercise!)
            .ToArray();
        for (var i = 0; i < exercises.Length; i++)
        {
            using var answer = JsonDocument.Parse(exercises[i].AnswerJson);
            var text =
                i < variant % 4
                    ? "I am still learning."
                    : answer.RootElement.GetProperty("expected").GetString();
            session.SubmitAnswer(
                exercises[i].Id,
                session.Revision,
                $"answer-{i}",
                new string('a', 64),
                JsonSerializer.Serialize(new { text }),
                AcademicBootstrap.Stable($"{key}-answer-{i}"),
                AcademicBootstrap.Stable($"{key}-answered-{i}"),
                at.AddMinutes(i - 3)
            );
        }
        session.Complete(
            session.Revision,
            "finish",
            AcademicBootstrap.Stable(key + "-completed"),
            at
        );
        db.Sessions.Add(session);
        db.Set<XpLedgerEntry>()
            .Add(
                new(
                    enrollment.UserId,
                    XpGrant.LessonCompleted(lesson.LogicalId!.Value),
                    session.Id,
                    at
                )
            );
        if (
            XpGrant.LessonPerfect(lesson.LogicalId!.Value, session.IsPerfect) is
            { } perfect
        )
            db.Set<XpLedgerEntry>()
                .Add(new(enrollment.UserId, perfect, session.Id, at));
    }
}
