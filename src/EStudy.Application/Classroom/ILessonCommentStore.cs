using EStudy.Domain.Classroom;

namespace EStudy.Application.Classroom;

public interface ILessonCommentStore
{
    Task<bool> AvailableAsync(
        long classId,
        long lessonId,
        CancellationToken ct
    );
    Task<LessonComment?> FindAsync(
        long lessonId,
        long id,
        CancellationToken ct
    );
    void Add(LessonComment comment);
}
