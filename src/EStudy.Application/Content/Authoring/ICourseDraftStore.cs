using EStudy.Domain.Content;

namespace EStudy.Application.Content.Authoring;

public interface ICourseDraftStore
{
    Task<Topic[]> FindTopicsAsync(Guid[] ids, CancellationToken ct);
    void RemoveCourse(CourseVersion course);
    void RemoveLesson(Lesson lesson);
    void RemoveSection(Section section);
    void RemoveExerciseBlock(ContentBlock block);
    void RemoveInstructionBlock(ContentBlock block);
    Task<bool> TryCommitAsync(CancellationToken ct);
}
