namespace EStudy.Domain.Learning;

// UC-05 (FR-04, BR-019): one enrollment pins a learner to a single
// published course version. Later sessions/progress (UC-06+) always
// hang off this enrollment; preview never creates one.
public enum EnrollmentStatus
{
    Active,
    Withdrawn,
    Completed,
}
