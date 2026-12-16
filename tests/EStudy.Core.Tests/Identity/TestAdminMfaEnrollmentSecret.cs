using EStudy.Application.Identity;

namespace EStudy.Core.Tests.Identity;

internal sealed class TestAdminMfaEnrollmentSecret(List<string> events)
    : IAdminMfaEnrollmentSecret
{
    internal bool Disposed { get; private set; }
    internal int SetupReads { get; private set; }
    public string ProtectedSecret => "new-factor";

    public string ReadSetupKey()
    {
        events.Add("reveal-setup-key");
        SetupReads++;
        return "setup-key";
    }

    public void Dispose()
    {
        events.Add("dispose-secret");
        Disposed = true;
    }
}
