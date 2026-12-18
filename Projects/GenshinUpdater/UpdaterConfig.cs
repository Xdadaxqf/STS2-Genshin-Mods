using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GenshinUpdater;

internal sealed class UpdaterConfig
{
    public const string DefaultManifestUrl = "https://sts2.zcsb.ltd/manifest.json";
    public const string DefaultFallbackManifestUrl = "https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases/latest/download/manifest.json";
    public const string DefaultSteamAppId = "2868840";

    [JsonPropertyName("schema_version")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("manifest_url")]
    public string ManifestUrl { get; set; } = DefaultManifestUrl;

    [JsonPropertyName("fallback_manifest_url")]
    public string FallbackManifestUrl { get; set; } = DefaultFallbackManifestUrl;

    [JsonPropertyName("steam_app_id")]
    public string SteamAppId { get; set; } = DefaultSteamAppId;

    [JsonPropertyName("manifest_timeout_seconds")]
    public int ManifestTimeoutSeconds { get; set; } = 15;

    [JsonPropertyName("request_timeout_seconds")]
    public int RequestTimeoutSeconds { get; set; } = 600;

    public static UpdaterConfig Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                var defaults = new UpdaterConfig();
                defaults.SaveIfMissing(path);
                Entry.Log("updater.json missing, created defaults at " + path);
                return defaults;
            }
            var config = JsonSerializer.Deserialize<UpdaterConfig>(File.ReadAllText(path), JsonDefaults.Options) ?? new UpdaterConfig();
            return config.Normalize();
        }
        catch (Exception ex)
        {
            Entry.Log("failed to load updater.json, using defaults: " + ex.Message);
            return new UpdaterConfig();
        }
    }

    UpdaterConfig Normalize()
    {
        if (string.IsNullOrWhiteSpace(ManifestUrl)) ManifestUrl = DefaultManifestUrl;
        if (string.IsNullOrWhiteSpace(FallbackManifestUrl)) FallbackManifestUrl = DefaultFallbackManifestUrl;
        if (string.IsNullOrWhiteSpace(SteamAppId)) SteamAppId = DefaultSteamAppId;
        ManifestTimeoutSeconds = Math.Clamp(ManifestTimeoutSeconds, 5, 300);
        RequestTimeoutSeconds = Math.Clamp(RequestTimeoutSeconds, 30, 3600);
        return this;
    }

    void SaveIfMissing(string path)
    {
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (!File.Exists(path))
            {
                File.WriteAllText(path, JsonSerializer.Serialize(this, JsonDefaults.Options) + System.Environment.NewLine, new UTF8Encoding(false));
            }
        }
        catch (Exception ex)
        {
            Entry.Log("could not write default updater.json: " + ex.Message);
        }
    }
}
