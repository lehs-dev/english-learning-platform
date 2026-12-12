namespace EStudy.Application.Identity.Administration;

public interface ITeacherApplicationReview
{
    Task DecideAsync(
        Guid admin,
        Guid id,
        DecideTeacherApplicationRequest input,
        CancellationToken ct
    );
}
