namespace EStudy.Application.Identity;

// A short-lived lease: implementations erase the raw secret when disposed.
public interface IAdminMfaEnrollmentSecret : IDisposable
{
    string ProtectedSecret { get; }
    string ReadSetupKey();
}
