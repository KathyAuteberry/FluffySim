using System;
using System.IO;
using Newtonsoft.Json;

namespace AnoMech;

internal static class ConfigurationMigration
{
    private const int DefaultServerVersion = 1;

    // New settings are stamped too, or a server picked after a fresh install would count as an old one.
    internal static Configuration Load(FileInfo currentFile, Func<Configuration?> loadCurrent)
    {
        var config = Read(currentFile, loadCurrent);
        if (config.Version < DefaultServerVersion) MoveToDefaultServer(config);
        return config;
    }

    private static void MoveToDefaultServer(Configuration config)
    {
        config.UseCustomRelay = false;
        config.RelayServerUrl = "";
        config.RelayGroupJson = "";
        config.RelayGroupOrigin = "";
        config.HostRelayUrl = "";
        config.RelayAccessToken = "";
        config.RelayTokenOrigin = "";
        config.Version = DefaultServerVersion;
    }

    private static Configuration Read(FileInfo currentFile, Func<Configuration?> loadCurrent)
    {
        if (currentFile.Exists) return loadCurrent() ?? new Configuration();
        var legacyFile = Path.Combine(currentFile.DirectoryName!, "AnoMech.json");
        if (!File.Exists(legacyFile)) return new Configuration();
        // Explicitly typed deserialization ignores old assembly-qualified $type metadata.
        return JsonConvert.DeserializeObject<Configuration>(File.ReadAllText(legacyFile),
            new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.None })
            ?? throw new InvalidDataException("The existing AnoMech settings could not be read. They have not been overwritten.");
    }
}
