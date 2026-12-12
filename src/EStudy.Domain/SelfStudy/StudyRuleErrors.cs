using EStudy.Domain.Common;

namespace EStudy.Domain.SelfStudy;

internal static class StudyRuleErrors
{
    internal static DomainException Invalid(string message) =>
        new("academic.invalid", message);
}
