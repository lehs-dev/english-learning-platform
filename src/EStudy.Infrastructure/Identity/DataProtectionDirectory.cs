using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Identity;

internal static class DataProtectionDirectory
{
    internal static DirectoryInfo Open(
        IConfiguration config,
        IHostEnvironment environment
    )
    {
        var keysPath = config["DataProtection:KeysPath"];
        if (string.IsNullOrWhiteSpace(keysPath))
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException(
                    "Configure DataProtection:KeysPath."
                );
            keysPath = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData
                ),
                "EStudy",
                "DataProtectionKeys"
            );
        }
        if (!Path.IsPathFullyQualified(keysPath))
            throw new InvalidOperationException(
                "DataProtection:KeysPath must be an absolute path."
            );
        var directory = OperatingSystem.IsWindows()
            ? Directory.CreateDirectory(keysPath)
            : Directory.CreateDirectory(
                keysPath,
                UnixFileMode.UserRead
                    | UnixFileMode.UserWrite
                    | UnixFileMode.UserExecute
            );
        // Do not chmod a directory supplied by the operator; reject an unsafe mount instead.
        if (
            !OperatingSystem.IsWindows()
            && (
                File.GetUnixFileMode(directory.FullName)
                & (
                    UnixFileMode.GroupRead
                    | UnixFileMode.GroupWrite
                    | UnixFileMode.GroupExecute
                    | UnixFileMode.OtherRead
                    | UnixFileMode.OtherWrite
                    | UnixFileMode.OtherExecute
                )
            ) != 0
        )
            throw new InvalidOperationException(
                "DataProtection:KeysPath must be private to the service account (mode 0700)."
            );
        var probe = Path.Combine(
            directory.FullName,
            $".write-test-{Guid.NewGuid():N}"
        );
        using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
        return directory;
    }
}
