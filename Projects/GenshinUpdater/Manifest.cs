using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace GenshinUpdater;

internal sealed class UpdaterManifest
{
    [JsonPropertyName("schema_version")]
    public int SchemaVersion { get; set; }

    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("release_tag")]
    public string ReleaseTag { get; set; } = "";

    [JsonPropertyName("published_at")]
    public string PublishedAt { get; set; } = "";

    [JsonPropertyName("min_game_version")]
    public string MinGameVersion { get; set; } = "";

    [JsonPropertyName("mods")]
    public List<ManifestMod>? Mods { get; set; }

    public void Validate()
    {
        if (SchemaVersion != 1) throw new UpdaterException($"不支持的更新清单版本：{SchemaVersion}");
        if (Mods == null || Mods.Count == 0) throw new UpdaterException("更新清单中没有模组条目");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var mod in Mods)
        {
            if (mod == null) throw new UpdaterException("更新清单包含空模组条目");
            if (!ManifestRules.IsSafeId(mod.Id)) throw new UpdaterException($"更新清单包含非法模组 ID：{mod.Id}");
            if (!seen.Add(mod.Id)) throw new UpdaterException($"更新清单包含重复模组 ID：{mod.Id}");
            if (!VersionComparer.IsValid(mod.Version)) throw new UpdaterException($"{mod.Id} 的版本号无效：{mod.Version}");
            if (!ManifestRules.IsSafeFileName(mod.ArchiveName)) throw new UpdaterException($"{mod.Id} 的压缩包文件名无效：{mod.ArchiveName}");
            if (!ManifestRules.IsSha256(mod.Sha256)) throw new UpdaterException($"{mod.Id} 的 SHA-256 无效");
            mod.Sha256 = mod.Sha256.ToLowerInvariant();
            if (mod.Size < 0) throw new UpdaterException($"{mod.Id} 的文件大小无效");
            if (!ManifestRules.IsHttpUrl(mod.Url) && !ManifestRules.IsHttpUrl(mod.FallbackUrl))
                throw new UpdaterException($"{mod.Id} 缺少有效的下载地址");
            if (!ManifestRules.IsHttpUrl(mod.Url)) mod.Url = "";
            if (!ManifestRules.IsHttpUrl(mod.FallbackUrl)) mod.FallbackUrl = "";
            mod.PreserveFiles = ManifestRules.NormalizePreserveList(mod.PreserveFiles);
        }
    }
}

internal sealed class ManifestMod
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("required")]
    public bool Required { get; set; } = true;

    [JsonPropertyName("archive_name")]
    public string ArchiveName { get; set; } = "";

    [JsonPropertyName("url")]
    public string Url { get; set; } = "";

    [JsonPropertyName("fallback_url")]
    public string FallbackUrl { get; set; } = "";

    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = "";

    [JsonPropertyName("preserve_files")]
    public List<string>? PreserveFiles { get; set; }

    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Id : Name;
}

internal static class ManifestRules
{
    static readonly Regex IdPattern = new("^[A-Za-z0-9][A-Za-z0-9_.-]{0,63}$", RegexOptions.Compiled);

    public static bool IsSafeId(string? id) => !string.IsNullOrEmpty(id) && IdPattern.IsMatch(id);

    public static bool IsSafeFileName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        if (name == "." || name == "..") return false;
        if (name.IndexOfAny(new[] { '/', '\\', ':' }) >= 0) return false;
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
        return string.Equals(Path.GetFileName(name), name, StringComparison.Ordinal);
    }

    public static bool IsSha256(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length != 64) return false;
        foreach (var ch in value)
        {
            if (!Uri.IsHexDigit(ch)) return false;
        }
        return true;
    }

    public static bool IsHttpUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        if (value.Any(char.IsControl) || value.Any(char.IsWhiteSpace)) return false;
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    public static List<string> NormalizePreserveList(List<string>? source)
    {
        var result = new List<string>();
        if (source == null) return result;
        foreach (var raw in source)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var normalized = raw.Replace('\\', '/').Trim();
            if (normalized.StartsWith("./", StringComparison.Ordinal)) normalized = normalized[2..];
            if (normalized.Length == 0 || normalized.StartsWith('/') || normalized.Contains(':')) continue;
            var segments = normalized.Split('/');
            var bad = false;
            foreach (var segment in segments)
            {
                if (segment.Length == 0 || segment == "." || segment == ".." || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                {
                    bad = true;
                    break;
                }
            }
            if (bad) continue;
            if (!result.Contains(normalized, StringComparer.OrdinalIgnoreCase)) result.Add(normalized);
        }
        return result;
    }
}
