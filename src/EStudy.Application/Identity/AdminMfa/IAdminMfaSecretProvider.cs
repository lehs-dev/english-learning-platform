namespace EStudy.Application.Identity;

public interface IAdminMfaSecretProvider
{
    IAdminMfaEnrollmentSecret CreateEnrollment(Guid userId);
    long? MatchTotp(
        Guid userId,
        string protectedSecret,
        string? code,
        DateTimeOffset now,
        long previouslyAcceptedStep
    );
}
