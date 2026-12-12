using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Media;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicDraftEditor(
    StudyDbContext db,
    ICourseRepository courses
)
{
    public async Task EditDraftAsync(
        Actor teacher,
        Guid id,
        CourseEdit input,
        CancellationToken ct
    )
    {
        if (!teacher.Has(Permissions.Create))
            throw new UseCaseException(
                403,
                "access.denied",
                "Thiếu quyền soạn khóa học."
            );
        var course = await courses.FindAsync(id, ct);
        if (course is null || course.AuthorId != teacher.Id)
            throw AcademicStudy.Missing();
        if (
            course.Revision != input.Revision
            || course.Status
                is not (
                    PublicationStatus.Draft
                    or PublicationStatus.ChangesRequested
                )
        )
            throw new UseCaseException(
                409,
                "academic.course_changed",
                "Chỉ sửa bản nháp hiện tại. Hãy tải lại."
            );
        var revision = Guid.NewGuid();
        try
        {
            await ApplyAsync(course, input, revision, ct);
        }
        catch (DomainException error)
        {
            var status =
                error.Code is "content.not_found" ? 404
                : error.Code is "content.section_not_empty" ? 409
                : 400;
            throw new UseCaseException(status, error.Code, error.Message);
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new UseCaseException(
                409,
                "academic.course_changed",
                "Khóa học đã thay đổi. Hãy tải lại."
            );
        }
    }

    private async Task ApplyAsync(
        CourseVersion course,
        CourseEdit input,
        Guid revision,
        CancellationToken ct
    )
    {
        switch (input.Action)
        {
            case "edit-course":
                await EditDetailsAsync(course, input, revision, ct);
                break;
            case "delete-course"
                when course.Status == PublicationStatus.Draft
                    && course.ReviewRequests.Count == 0:
                db.RemoveRange(
                    course
                        .Lessons.SelectMany(lesson => lesson.Blocks)
                        .Select(block => block.Video)
                        .OfType<VideoAttachment>()
                );
                db.RemoveRange(course.Contributors);
                db.RemoveRange(course.Lessons);
                db.Remove(course);
                break;
            case "delete-lesson" when input.LessonId is Guid lesson:
                var removedLesson = course.RemoveLesson(lesson, revision);
                db.RemoveRange(
                    removedLesson
                        .Blocks.Select(block => block.Video)
                        .OfType<VideoAttachment>()
                );
                db.Remove(removedLesson);
                break;
            case "delete-section" when input.SectionId is Guid section:
                db.Remove(course.RemoveEmptySection(section, revision));
                break;
            case "delete-exercise"
                when input.LessonId is Guid lesson
                    && input.BlockId is Guid block:
                db.Remove(course.RemoveExercise(lesson, block, revision));
                break;
            case "edit-exercise"
                when input.LessonId is Guid lesson
                    && input.BlockId is Guid block:
                course.EditTypingExercise(
                    lesson,
                    block,
                    input.Prompt ?? "",
                    input.Answer ?? "",
                    revision
                );
                break;
            case "edit-instruction"
                when input.LessonId is Guid lesson
                    && input.BlockId is Guid block:
                course.EditInstructionBlock(
                    lesson,
                    block,
                    input.Prompt ?? "",
                    input.RequiresAcknowledgment,
                    revision
                );
                break;
            case "delete-instruction"
                when input.LessonId is Guid lesson
                    && input.BlockId is Guid block:
                var removed = course.RemoveInstructionBlock(
                    lesson,
                    block,
                    revision
                );
                if (removed.Video is { } video)
                    db.Remove(video);
                db.Remove(removed);
                break;
            default:
                throw AcademicStudy.Invalid(
                    "Không thể thực hiện thao tác này trên bản nháp."
                );
        }
    }

    private async Task EditDetailsAsync(
        CourseVersion course,
        CourseEdit input,
        Guid revision,
        CancellationToken ct
    )
    {
        ProficiencyLevel? level = null;
        if (input.Level is not null)
        {
            if (!CourseInput.TryParseLevel(input.Level, out var parsed))
                throw AcademicStudy.Invalid("Chọn trình độ A1–C2.");
            level = parsed;
        }
        Topic[]? topics = null;
        if (input.Topics is not null)
        {
            var ids = CourseInput
                .ResolveTopics(input.Topics)
                .Select(topic => topic.Id)
                .ToArray();
            topics = await db
                .Topics.Where(topic => ids.Contains(topic.Id))
                .ToArrayAsync(ct);
            if (topics.Length != ids.Length)
                throw AcademicStudy.Invalid("Danh mục chủ đề chưa sẵn sàng.");
        }
        course.EditDetails(
            input.Title ?? "",
            input.Summary,
            input.Objective,
            revision,
            level,
            topics: topics
        );
    }
}
