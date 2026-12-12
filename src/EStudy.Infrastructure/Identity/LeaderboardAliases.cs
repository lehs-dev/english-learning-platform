using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EStudy.Domain.Engagement;

namespace EStudy.Infrastructure.Identity;

internal sealed class LeaderboardAliases(byte[] secret)
{
    public string For(Guid learnerId, LeaderboardPeriod window)
    {
        var context = string.Create(
            CultureInfo.InvariantCulture,
            $"{(int)window.Kind}:{window.StartUtc?.UtcTicks ?? 0}:{learnerId:D}"
        );
        var digest = HMACSHA256.HashData(
            secret,
            Encoding.UTF8.GetBytes(context)
        );
        return "Học viên "
            + Convert.ToHexString(digest.AsSpan(0, 10)).ToLowerInvariant();
    }

    public static LeaderboardAliases Load(DirectoryInfo directory)
    {
        var keyPath = Path.Combine(directory.FullName, "leaderboard-alias.key");
        if (!File.Exists(keyPath))
            CreateKey(directory, keyPath);
        if (
            !OperatingSystem.IsWindows()
            && File.GetUnixFileMode(keyPath)
                != (UnixFileMode.UserRead | UnixFileMode.UserWrite)
        )
            throw new InvalidOperationException(
                "The leaderboard alias key must be private to the service account (mode 0600)."
            );
        var secret = File.ReadAllBytes(keyPath);
        if (secret.Length != 32)
            throw new InvalidOperationException(
                "The leaderboard alias key is invalid."
            );
        return new LeaderboardAliases(secret);
    }

    private static void CreateKey(DirectoryInfo directory, string keyPath)
    {
        var temporary = Path.Combine(
            directory.FullName,
            $".leaderboard-alias-{Guid.NewGuid():N}"
        );
        try
        {
            var options = new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
            };
            if (!OperatingSystem.IsWindows())
                options.UnixCreateMode =
                    UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using (var file = new FileStream(temporary, options))
            {
                file.Write(RandomNumberGenerator.GetBytes(32));
                file.Flush(flushToDisk: true);
            }
            try
            {
                File.Move(temporary, keyPath, overwrite: false);
            }
            catch (IOException) when (File.Exists(keyPath))
            { /* Another process installed the stable key. */
            }
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
