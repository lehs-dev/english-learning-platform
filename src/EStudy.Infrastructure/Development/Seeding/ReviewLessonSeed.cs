using EStudy.Application.Content;
using EStudy.Domain.Content;
using EStudy.Infrastructure.Development;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.SelfStudy.Catalog;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Development.Seeding;

internal static class ReviewLessonSeed
{
    internal static ReviewLessonFixture[] ReviewLessonFixtures(
        EmbeddedStudyCatalog catalog
    ) =>
        [
            new(
                new(
                    DemoBootstrap.Stable("course-review"),
                    DemoBootstrap.Stable("version-review"),
                    DemoBootstrap.Teacher,
                    ["speaking", "listening"]
                ),
                DemoBootstrap.Stable("review-review"),
                null,
                "Luyện giao tiếp tại quán cà phê qua tình huống gọi món, chọn đồ uống và thanh toán.",
                "Gọi đồ uống bằng mẫu câu lịch sự và hiểu những câu hỏi thường gặp của nhân viên.",
                ["an-uong"],
                ["Gọi món và đồ uống"]
            ),
            new(
                ManualCourseSeed.Polish("service", 4, ["speaking", "writing"]),
                DemoBootstrap.Stable("polish-course-service-review"),
                null,
                "Bốn bài B1 về tiếp nhận sự cố, hỗ trợ khách, viết email cập nhật và bàn giao trong nhóm kỹ thuật.",
                "Hỏi rõ triệu chứng của sự cố, hướng dẫn từng bước bằng tiếng Anh và thống nhất người phụ trách cùng thời hạn phản hồi.",
                [
                    "cong-nghe",
                    "dich-vu-khach-hang",
                    "email-cong-viec",
                    "hop-hanh",
                ],
                [
                    "Tiếp nhận và chẩn đoán sự cố",
                    "Xác nhận vấn đề và hỗ trợ khách",
                    "Viết email cập nhật tiến độ",
                    "Bàn giao và thống nhất bước tiếp theo",
                ]
            ),
            new(
                ManualCourseSeed.Polish("health", 3, ["speaking", "listening"]),
                DemoBootstrap.Stable("polish-course-health-review"),
                null,
                "Hội thoại A2 khi hỏi thăm sức khỏe và liên hệ phòng khám để đặt, xác nhận hoặc đổi lịch hẹn.",
                "Mô tả ngắn gọn tình trạng và thời gian bắt đầu, hỏi giờ trống và xác nhận thông tin lịch hẹn.",
                [
                    "suc-khoe",
                    "health-booking",
                    "health-confirmation",
                    "health-reschedule",
                ],
                [
                    "Hỏi thăm và mô tả tình trạng",
                    "Gọi điện đặt lịch",
                    "Xác nhận lịch và giờ đến",
                    "Đổi hoặc hủy lịch hẹn",
                ]
            ),
            new(
                ManualCourseSeed.Polish(
                    "small-talk",
                    0,
                    ["speaking", "vocabulary"]
                ),
                null,
                PolishDraftRevision(catalog, "small-talk"),
                "Hội thoại A1 về thời tiết, gia đình và cách bắt đầu, kết thúc cuộc trò chuyện.",
                "Dùng câu hỏi ngắn để mở chuyện, trả lời tự nhiên và nói lời tạm biệt phù hợp.",
                [
                    "thoi-tiet",
                    "gia-dinh",
                    "giao-tiep-hang-ngay",
                    "small-talk-close",
                ],
                [
                    "Mở chuyện về thời tiết",
                    "Trò chuyện về gia đình",
                    "Chào hỏi hằng ngày",
                    "Kết thúc cuộc trò chuyện",
                ]
            ),
            new(
                ManualCourseSeed.Polish("advanced", 4, ["writing", "grammar"]),
                null,
                PolishDraftRevision(catalog, "advanced"),
                "Luyện các lựa chọn ngôn ngữ C1 để điều chỉnh mức độ quả quyết, văn phong, lập luận và trọng tâm thông tin.",
                "Chọn cách diễn đạt phù hợp với người đọc, mức độ chắc chắn của bằng chứng và mục đích giao tiếp.",
                [
                    "advanced-hedging",
                    "advanced-register",
                    "lo-trinh-b2/bai-2",
                    "advanced-emphasis",
                ],
                [
                    "Điều chỉnh mức độ quả quyết",
                    "Chọn văn phong phù hợp",
                    "Lập luận trong tình huống giả định",
                    "Nhấn mạnh trọng tâm thông tin",
                ]
            ),
        ];

    private static Guid PolishDraftRevision(
        EmbeddedStudyCatalog catalog,
        string key
    )
    {
        var source = SampleCourseSeed
            .Courses.Single(course => course.Key == key)
            .Sources[^1];
        var activityId =
            "go-cau/" + (source.Contains('/') ? source : source + "/bai-1");
        var last = catalog.Find(activityId, "translate")!.Items[^1];
        return DemoBootstrap.Stable(
            $"polish-course-{key}-{source}-rev-{last.Id}"
        );
    }

    internal static bool IsOriginalReviewFixture(
        CourseVersion version,
        ReviewLessonFixture fixture
    )
    {
        if (
            version.AuthorId != fixture.Course.AuthorId
            || version.CourseId != fixture.Course.CourseId
            || version.ArchivedAt is not null
            || version.Lessons.Count != fixture.LessonKeys.Length
            || !version.Lessons.All(lesson =>
                lesson.Blocks.Any(block =>
                    block.SchemaVersion is "typing/1" or "typing/2"
                )
            )
        )
            return false;
        return fixture.OriginalRequestId is Guid id
            ? version.ReviewRequests.Count == 1
                && version.ReviewRequests[0].Id == id
            : version.Status == PublicationStatus.Draft
                && version.Revision == fixture.OriginalDraftRevision;
    }

    internal static Task PrepareReviewLessonsAsync(
        StudyDbContext db,
        CourseVersion draft,
        IReadOnlyDictionary<string, LessonSample> teaching,
        ReviewLessonFixture fixture,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        draft.EditDetails(
            draft.Title,
            fixture.Summary,
            fixture.Objective,
            Guid.NewGuid()
        );
        return PublishedLessonSeed.ReplaceSampleLessonsAsync(
            db,
            draft,
            teaching,
            fixture.LessonKeys,
            now,
            ct,
            fixture.LessonTitles
        );
    }

    internal static async Task UpgradeReviewLessonsAsync(
        StudyDbContext db,
        ICourseRepository courses,
        CoursePublicationStore publications,
        IReadOnlyDictionary<string, LessonSample> teaching,
        ReviewLessonFixture fixture,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        await using var transaction =
            await GovernanceSecurityTransaction.BeginAsync(db, ct);
        await publications.AcquireAsync(
            fixture.Course.CourseId,
            PublicationLock.Exclusive,
            ct
        );
        var version = await courses.FindAsync(fixture.Course.SourceId, ct);
        if (
            version is null
            || version.Status
                is not (
                    PublicationStatus.Draft
                    or PublicationStatus.InReview
                    or PublicationStatus.Approved
                )
            || !IsOriginalReviewFixture(version, fixture)
            || await db.Enrollments.AnyAsync(
                enrollment => enrollment.CourseVersionId == version.Id,
                ct
            )
        )
            return;

        var previousStatus = version.Status;
        if (previousStatus == PublicationStatus.InReview)
        {
            var open = version.ReviewRequests[0];
            if (
                open.Id != version.OpenReviewRequestId
                || open.AssignedReviewerId.HasValue
            )
                return;
            version.RequestChanges(
                DemoBootstrap.Admin,
                "EStudy cập nhật khóa mẫu để bổ sung bài giảng và trắc nghiệm.",
                Guid.NewGuid(),
                now,
                open.Id
            );
        }
        else if (previousStatus == PublicationStatus.Approved)
            version.ReopenApprovedForEditing(version.AuthorId, Guid.NewGuid());

        // Remove the old exercises before inserting replacements at the same positions.
        // Both saves and the new review round are committed together.
        foreach (var lesson in version.Lessons)
        foreach (
            var block in lesson
                .Blocks.Where(block => block.Exercise is not null)
                .ToArray()
        )
            version.RemoveExercise(lesson.Id, block.Id, Guid.NewGuid());
        await db.SaveChangesAsync(ct);

        await PrepareReviewLessonsAsync(
            db,
            version,
            teaching,
            fixture,
            now,
            ct
        );
        if (previousStatus != PublicationStatus.Draft)
            version.SubmitForReview(
                Guid.NewGuid(),
                DemoBootstrap.Stable($"sample-lesson-review-{version.Id}"),
                now
            );
        db.Add(
            new GovernanceAuditLog(
                DemoBootstrap.Admin,
                "academic.sample_lessons.upgrade",
                "CourseVersion",
                version.Id,
                now,
                version.Revision,
                new
                {
                    previousStatus = previousStatus.ToString(),
                    status = version.Status.ToString(),
                    lessonCount = version.Lessons.Count,
                }
            )
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
