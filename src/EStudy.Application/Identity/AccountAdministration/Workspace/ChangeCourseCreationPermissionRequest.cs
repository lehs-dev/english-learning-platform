namespace EStudy.Application.Identity.Administration;

public sealed record ChangeCourseCreationPermissionRequest(
    Guid Revision,
    bool? CanCreateCourses
);
