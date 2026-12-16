using EStudy.Application.Content;
using EStudy.Application.Identity;

namespace EStudy.Application.Content.QuestionBank;

public interface ICourseQuizAuthoring
{
    Task<CourseDto> SaveQuizAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid? blockId,
        SaveQuizRequest input,
        CancellationToken ct
    );
}
