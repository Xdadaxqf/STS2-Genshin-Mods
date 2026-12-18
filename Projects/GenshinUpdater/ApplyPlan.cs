using System.Text.Json.Serialization;

namespace GenshinUpdater;

internal sealed class ApplyPlan
{
    [JsonPropertyName("schema_version")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("release_tag")]
    public string ReleaseTag { get; set; } = "";

    [JsonPropertyName("created_at")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("game_dir")]
    public string GameDir { get; set; } = "";

    [JsonPropertyName("mods_dir")]
    public string ModsDir { get; set; } = "";

    [JsonPropertyName("staging_dir")]
    public string StagingDir { get; set; } = "";

    [JsonPropertyName("staging_files_dir")]
    public string StagingFilesDir { get; set; } = "";

    [JsonPropertyName("game_exe")]
    public string GameExe { get; set; } = "";

    [JsonPropertyName("game_pid")]
    public int GamePid { get; set; }

    [JsonPropertyName("steam_app_id")]
    public string SteamAppId { get; set; } = "";

    [JsonPropertyName("steam_launch")]
    public bool SteamLaunch { get; set; }

    [JsonPropertyName("mods")]
    public List<ApplyMod> Mods { get; set; } = new();
}

internal sealed class ApplyMod
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "zip";

    [JsonPropertyName("archive_name")]
    public string ArchiveName { get; set; } = "";

    [JsonPropertyName("archive_path")]
    public string ArchivePath { get; set; } = "";

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = "";

    [JsonPropertyName("target_dir")]
    public string TargetDir { get; set; } = "";

    [JsonPropertyName("preserve_files")]
    public List<string> PreserveFiles { get; set; } = new();

    [JsonPropertyName("files")]
    public List<ApplyFile> Files { get; set; } = new();
}

internal sealed class ApplyFile
{
    [JsonPropertyName("source_path")]
    public string SourcePath { get; set; } = "";

    [JsonPropertyName("relative_path")]
    public string RelativePath { get; set; } = "";

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = "";

    [JsonPropertyName("preserve_if_exists")]
    public bool PreserveIfExists { get; set; }
}
