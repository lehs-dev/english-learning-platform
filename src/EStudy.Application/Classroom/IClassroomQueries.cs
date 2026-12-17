using EStudy.Domain.Classroom;

namespace EStudy.Application.Classroom;

public interface IClassroomQueries
{
    Task<IReadOnlyList<ClassLessonProgress>> ProgressAsync(
        Guid learner,
        long classId,
        CancellationToken ct
    );
    Task<IReadOnlyList<ClassCard>> OpenClassesAsync(
        Guid? teacherId,
        CancellationToken ct
    );
    Task<IReadOnlyList<TeacherCard>> TeachersAsync(CancellationToken ct);
    Task<IReadOnlyList<ClassReview>> ReviewsAsync(
        long classId,
        CancellationToken ct
    );
    Task<IReadOnlyList<ClassReview>> PendingAsync(CancellationToken ct);
    Task<IReadOnlyList<ClassEnrollment>> ActiveEnrollmentsAsync(
        long classId,
        CancellationToken ct
    );
    Task<IReadOnlyList<CommentView>> CommentsAsync(
        long classId,
        long lessonId,
        bool moderator,
        CancellationToken ct
    );
}
