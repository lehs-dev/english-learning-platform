using EStudy.Application.Identity;

namespace EStudy.Application.Content.Authoring;

public interface ICourseDraftEditor
{
    Task EditDraftAsync(
        Actor teacher,
        Guid id,
        EditCourseDraftRequest input,
        CancellationToken ct
    );
}
