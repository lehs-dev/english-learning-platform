namespace EStudy.Application.SelfStudy.Profiles;

public interface IStudyAttendance
{
    Task CheckInAsync(Guid learner, CancellationToken ct);
}
