using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Content.Authoring;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Application.Content.Authoring;

public sealed class CourseDraftEditorService(
    ICourseDraftStore drafts,
    ICourseRepository courses
) : ICourseDraftEditor
{
    public async Task EditDraftAsync(
        Actor teacher,
        Guid versionId,
        EditCourseDraftRequest request,
        CancellationToken ct
    )
    {
        if (!teacher.Has(Permissions.Create))
            throw new UseCaseException(
                403,
                "access.denied",
                "Thiếu quyền soạn khóa học."
            );
        var course = await courses.FindAsync(versionId, ct);
        if (course is null || course.AuthorId != teacher.Id)
            throw DraftNotFound();
        if (
            course.Revision != request.Revision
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
        var nextRevision = Guid.NewGuid();
        try
        {
            await ApplyAsync(course, request, nextRevision, ct);
        }
        catch (DomainException error)
        {
            var status =
                error.Code is "content.not_found" ? 404
                : error.Code is "content.section_not_empty" ? 409
                : 400;
            throw new UseCaseException(status, error.Code, error.Message);
        }
        if (!await drafts.TryCommitAsync(ct))
            throw new UseCaseException(
                409,
                "academic.course_changed",
                "Khóa học đã thay đổi. Hãy tải lại."
            );
    }

    private async Task ApplyAsync(
        CourseVersion course,
        EditCourseDraftRequest request,
        Guid nextRevision,
        CancellationToken ct
    )
    {
        switch (request.Action)
        {
            case "edit-course":
                await EditDetailsAsync(course, request, nextRevision, ct);
                break;
            case "delete-course"
                when course.Status == PublicationStatus.Draft
                    && course.ReviewRequests.Count == 0:
                drafts.RemoveCourse(course);
                break;
            case "delete-lesson" when request.LessonId is Guid lesson:
                var removedLesson = course.RemoveLesson(lesson, nextRevision);
                drafts.RemoveLesson(removedLesson);
                break;
            case "delete-section" when request.SectionId is Guid section:
                drafts.RemoveSection(
                    course.RemoveEmptySection(section, nextRevision)
                );
                break;
            case "delete-exercise"
                when request.LessonId is Guid lesson
                    && request.BlockId is Guid block:
                drafts.RemoveExerciseBlock(
                    course.RemoveExercise(lesson, block, nextRevision)
                );
                break;
            case "edit-exercise"
                when request.LessonId is Guid lesson
                    && request.BlockId is Guid block:
                course.EditTypingExercise(
                    lesson,
                    block,
                    request.Prompt ?? "",
                    request.Answer ?? "",
                    nextRevision
                );
                break;
            case "edit-instruction"
                when request.LessonId is Guid lesson
                    && request.BlockId is Guid block:
                course.EditInstructionBlock(
                    lesson,
                    block,
                    request.Prompt ?? "",
                    request.RequiresAcknowledgment,
                    nextRevision
                );
                break;
            case "delete-instruction"
                when request.LessonId is Guid lesson
                    && request.BlockId is Guid block:
                var removed = course.RemoveInstructionBlock(
                    lesson,
                    block,
                    nextRevision
                );
                drafts.RemoveInstructionBlock(removed);
                break;
            default:
                throw InvalidDraftChange(
                    "Không thể thực hiện thao tác này trên bản nháp."
                );
        }
    }

    private async Task EditDetailsAsync(
        CourseVersion course,
        EditCourseDraftRequest request,
        Guid nextRevision,
        CancellationToken ct
    )
    {
        ProficiencyLevel? level = null;
        if (request.Level is not null)
        {
            if (!CourseInput.TryParseLevel(request.Level, out var parsed))
                throw InvalidDraftChange("Chọn trình độ A1–C2.");
            level = parsed;
        }
        Topic[]? topics = null;
        if (request.Topics is not null)
        {
            var ids = CourseInput
                .ResolveTopics(request.Topics)
                .Select(topic => topic.Id)
                .ToArray();
            topics = await drafts.FindTopicsAsync(ids, ct);
            if (topics.Length != ids.Length)
                throw InvalidDraftChange("Danh mục chủ đề chưa sẵn sàng.");
        }
        course.EditDetails(
            request.Title ?? "",
            request.Summary,
            request.Objective,
            nextRevision,
            level,
            topics: topics
        );
    }

    private static UseCaseException InvalidDraftChange(string message) =>
        new(400, "academic.invalid", message);

    private static UseCaseException DraftNotFound() =>
        new(
            404,
            "academic.not_found",
            "Không tìm thấy nội dung hoặc phiên học."
        );
}
