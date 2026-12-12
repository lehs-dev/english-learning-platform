using EStudy.Domain.Common;

namespace EStudy.Domain.Identity;

// An immutable submission snapshot, not an API DTO. Do not log or project it into audit.
public sealed class TeacherApplicationForm
{
    private TeacherApplicationForm() { }

    public const int FullNameMaxLength = 160;
    public const int DetailMaxLength = 2000;

    public TeacherApplicationForm(
        string? fullName,
        string? bio,
        string? teachingExperience,
        string? motivation,
        string? qualificationSummary
    )
    {
        FullName = RequireField(fullName, FullNameMaxLength);
        Bio = RequireField(bio, DetailMaxLength);
        TeachingExperience = RequireField(teachingExperience, DetailMaxLength);
        Motivation = RequireField(motivation, DetailMaxLength);
        QualificationSummary = RequireField(
            qualificationSummary,
            DetailMaxLength
        );
    }

    public string FullName { get; private set; } = null!;
    public string Bio { get; private set; } = null!;
    public string TeachingExperience { get; private set; } = null!;
    public string Motivation { get; private set; } = null!;
    public string QualificationSummary { get; private set; } = null!;

    private static string RequireField(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maximumLength)
            throw new DomainException(
                "teacher_application.invalid_form",
                "Each application field is required and must respect its length limit."
            );

        return value;
    }
}
