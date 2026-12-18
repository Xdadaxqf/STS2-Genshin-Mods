using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace GenshinUpdater;

internal static class VersionComparer
{
    struct ParsedVersion
    {
        public long[] Core;
        public string[] Pre;
    }

    static bool TryParse(string? input, out ParsedVersion parsed)
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(input)) return false;
        var text = input.Trim();
        if (text.StartsWith('v') || text.StartsWith('V')) text = text[1..];
        var plus = text.IndexOf('+');
        if (plus >= 0) text = text[..plus];
        if (text.Length == 0) return false;

        string corePart = text;
        var prePart = "";
        var dash = text.IndexOf('-');
        if (dash >= 0)
        {
            corePart = text[..dash];
            prePart = text[(dash + 1)..];
        }
        if (corePart.Length == 0) return false;
        var coreSegments = corePart.Split('.');
        if (coreSegments.Length == 0 || coreSegments.Length > 4) return false;
        var core = new long[4];
        for (var i = 0; i < coreSegments.Length; i++)
        {
            if (!long.TryParse(coreSegments[i], NumberStyles.None, CultureInfo.InvariantCulture, out var value)) return false;
            core[i] = value;
        }
        var pre = prePart.Length == 0 ? Array.Empty<string>() : prePart.Split('.');
        foreach (var id in pre)
        {
            if (id.Length == 0) return false;
            foreach (var ch in id)
            {
                if (!char.IsLetterOrDigit(ch) && ch != '-') return false;
            }
        }
        parsed = new ParsedVersion { Core = core, Pre = pre };
        return true;
    }

    public static bool IsValid(string? value) => TryParse(value, out _);

    public static int Compare(string? left, string? right)
    {
        var okLeft = TryParse(left, out var a);
        var okRight = TryParse(right, out var b);
        if (!okLeft && !okRight) return string.Compare(left ?? "", right ?? "", StringComparison.OrdinalIgnoreCase);
        if (!okLeft) return -1;
        if (!okRight) return 1;

        for (var i = 0; i < 4; i++)
        {
            var cmp = a.Core[i].CompareTo(b.Core[i]);
            if (cmp != 0) return cmp;
        }
        var aPre = a.Pre.Length > 0;
        var bPre = b.Pre.Length > 0;
        if (!aPre && !bPre) return 0;
        if (!aPre) return 1;
        if (!bPre) return -1;

        var count = Math.Min(a.Pre.Length, b.Pre.Length);
        for (var i = 0; i < count; i++)
        {
            var x = a.Pre[i];
            var y = b.Pre[i];
            var xNumeric = long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var xNum);
            var yNumeric = long.TryParse(y, NumberStyles.None, CultureInfo.InvariantCulture, out var yNum);
            int cmp;
            if (xNumeric && yNumeric) cmp = xNum.CompareTo(yNum);
            else if (xNumeric) cmp = -1;
            else if (yNumeric) cmp = 1;
            else cmp = string.Compare(x, y, StringComparison.Ordinal);
            if (cmp != 0) return cmp;
        }
        return a.Pre.Length.CompareTo(b.Pre.Length);
    }
}

internal sealed class LocalModInfo
{
    public string Id { get; init; } = "";
    public bool HasDirectory { get; set; }
    public string? Version { get; set; }
    public bool Installed => HasDirectory && !string.IsNullOrWhiteSpace(Version);
}

internal static class LocalMods
{
    public static LocalModInfo Read(string modsDir, string id)
    {
        var info = new LocalModInfo { Id = id };
        var dir = Path.Combine(modsDir, id);
        if (!Directory.Exists(dir)) return info;
        info.HasDirectory = true;
        var metaPath = Path.Combine(dir, id + ".json");
        if (!File.Exists(metaPath)) return info;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(metaPath), new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("version", out var versionElement) &&
                versionElement.ValueKind == JsonValueKind.String)
            {
                var version = versionElement.GetString();
                if (!string.IsNullOrWhiteSpace(version)) info.Version = version.Trim();
            }
        }
        catch (Exception ex)
        {
            Entry.Log($"could not read {metaPath}: {ex.Message}");
        }
        return info;
    }

    public static string? ResolveModFilePath(string modsDir, string id, string relativePath)
    {
        try
        {
            var modDir = Path.GetFullPath(Path.Combine(modsDir, id));
            var full = Path.GetFullPath(Path.Combine(modDir, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            var prefix = modDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? full : null;
        }
        catch
        {
            return null;
        }
    }

    public static string ComputeFileSha256(string path)
    {
        using var stream = File.OpenRead(path);
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }

    public static bool FileMatches(string path, long expectedSize, string expectedSha256)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists) return false;
            if (expectedSize > 0 && info.Length != expectedSize) return false;
            var hash = ComputeFileSha256(path);
            return string.Equals(hash, expectedSha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Entry.Log($"could not verify local file {path}: {ex.Message}");
            return false;
        }
    }
}
