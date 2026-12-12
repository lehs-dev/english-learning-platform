using System.Security.Cryptography;
using System.Text;

namespace EStudy.Domain.Common;

public static class StableIdentifier
{
    // This namespace is part of persisted identifiers; changing it would create different records.
    private const string Namespace = "estudy-v62:";

    public static Guid Create(string key) =>
        new(
            SHA256
                .HashData(Encoding.UTF8.GetBytes(Namespace + key))
                .AsSpan(0, 16)
        );
}
