using System.Diagnostics;
using System.IO;
using Realms;

namespace LazerDifficultyCleaner.GUI;

public sealed class OsuLazerService
{
    private const ulong SupportedSchemaVersion = 52;

    public string GetRealmPath(string osuPath) => Path.Combine(osuPath, "client.realm");

    public RealmConfiguration CreateRealmConfiguration(string realmPath)
    {
        string fallback = Path.Combine(Path.GetTempPath(), "osu-lazer-cleaner-realm");
        Directory.CreateDirectory(fallback);

        return new RealmConfiguration(realmPath)
        {
            IsDynamic = true,
            SchemaVersion = SupportedSchemaVersion,
            FallbackPipePath = fallback,
        };
    }

    public string CreateBackup(string realmPath)
    {
        string directory =
            Path.GetDirectoryName(realmPath)
            ?? throw new InvalidOperationException(
                "Could not determine the client.realm directory."
            );

        string timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmssfff");
        string backupPath = Path.Combine(
            directory,
            $"client.before-difficulty-cleaner.{timestamp}.realm"
        );

        File.Copy(realmPath, backupPath, overwrite: false);
        return backupPath;
    }

    public bool IsRunning()
    {
        return Process
            .GetProcesses()
            .Any(process =>
            {
                try
                {
                    return process.ProcessName.Equals("osu!", StringComparison.OrdinalIgnoreCase)
                        || process.ProcessName.Equals(
                            "osu!lazer",
                            StringComparison.OrdinalIgnoreCase
                        )
                        || process.ProcessName.Equals(
                            "osu!desktop",
                            StringComparison.OrdinalIgnoreCase
                        );
                }
                catch
                {
                    return false;
                }
            });
    }
}
