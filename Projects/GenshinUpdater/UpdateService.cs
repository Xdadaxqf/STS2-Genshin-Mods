using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Godot;
using FileAccess = System.IO.FileAccess;
using HttpClient = System.Net.Http.HttpClient;

namespace GenshinUpdater;

internal sealed class UpdateService
{
    readonly UpdaterConfig _config;
    readonly string _gameDir;
    readonly string _modsDir;
    readonly string _stagingDir;
    readonly string _gameExe;

    public string StagingDir => _stagingDir;

    public UpdateService(UpdaterConfig config, string gameDir, string modsDir)
    {
        _config = config;
        _gameDir = gameDir;
        _modsDir = modsDir;
        _stagingDir = Path.Combine(modsDir, "_updater_staging");
        _gameExe = ResolveGameExe(gameDir);
    }

    public static string SafeDirectoryName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "latest";
        var trimmed = value.Trim();
        var chars = new char[trimmed.Length];
        for (var i = 0; i < trimmed.Length; i++)
        {
            var ch = trimmed[i];
            chars[i] = char.IsLetterOrDigit(ch) || ch == '.' || ch == '-' || ch == '_' ? ch : '_';
        }
        var result = new string(chars).Trim('.', '_');
        if (result.Length == 0 || result == "." || result == "..") return "latest";
        if (result.Length > 80) result = result[..80];
        return result;
    }

    public string GetTagDir(UpdaterManifest manifest) => Path.Combine(_stagingDir, SafeDirectoryName(manifest.ReleaseTag));

    public async Task<UpdaterManifest> FetchManifestAsync()
    {
        var urls = new List<string>();
        if (ManifestRules.IsHttpUrl(_config.ManifestUrl)) urls.Add(_config.ManifestUrl);
        if (ManifestRules.IsHttpUrl(_config.FallbackManifestUrl) &&
            !urls.Contains(_config.FallbackManifestUrl, StringComparer.OrdinalIgnoreCase))
        {
            urls.Add(_config.FallbackManifestUrl);
        }
        if (urls.Count == 0) throw new UpdaterException("updater.json 中没有有效的更新清单地址。");

        var errors = new List<string>();
        using var handler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(_config.ManifestTimeoutSeconds) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("GenshinUpdater/" + Entry.Version);

        foreach (var url in urls)
        {
            try
            {
                Entry.Log("fetching manifest: " + url);
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync();
                var manifest = JsonSerializer.Deserialize<UpdaterManifest>(json, JsonDefaults.Options)
                    ?? throw new UpdaterException("更新清单为空");
                manifest.Validate();
                Entry.Log($"manifest ok: release={manifest.ReleaseTag} channel={manifest.Channel} mods={manifest.Mods?.Count ?? 0}");
                return manifest;
            }
            catch (Exception ex)
            {
                errors.Add($"{url}: {ex.Message}");
                Entry.Log($"manifest endpoint failed ({url}): {ex.Message}");
            }
        }
        throw new UpdaterException("无法获取更新清单，请检查网络后重试。\n" + string.Join("\n", errors));
    }

    public async Task<ApplyMod> DownloadAndVerifyAsync(
        ManifestMod mod,
        string tagDir,
        Action<long, long>? onProgress)
    {
        Directory.CreateDirectory(tagDir);
        var destination = Path.Combine(tagDir, mod.ArchiveName);
        if (File.Exists(destination) && await MatchesAsync(destination, mod))
        {
            Entry.Log($"reusing verified archive {mod.ArchiveName}");
            onProgress?.Invoke(1, 1);
            return BuildApplyMod(mod, destination);
        }

        var urls = new List<string>();
        if (!string.IsNullOrWhiteSpace(mod.Url)) urls.Add(mod.Url);
        if (!string.IsNullOrWhiteSpace(mod.FallbackUrl) &&
            !urls.Contains(mod.FallbackUrl, StringComparer.OrdinalIgnoreCase))
        {
            urls.Add(mod.FallbackUrl);
        }

        var errors = new List<string>();
        var partPath = destination + ".part";
        using var handler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All, AllowAutoRedirect = true };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(_config.RequestTimeoutSeconds) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("GenshinUpdater/" + Entry.Version);

        foreach (var url in urls)
        {
            try
            {
                DeleteQuietly(partPath);
                Entry.Log($"downloading {mod.Id} {mod.Version}: {url}");
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength ?? mod.Size;
                long received;
                await using (var source = await response.Content.ReadAsStreamAsync())
                await using (var file = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                {
                    var buffer = new byte[81920];
                    received = 0;
                    var lastTick = System.Environment.TickCount;
                    int read;
                    while ((read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length))) > 0)
                    {
                        await file.WriteAsync(buffer.AsMemory(0, read));
                        received += read;
                        var now = System.Environment.TickCount;
                        if (now - lastTick >= 100 || (total > 0 && received >= total))
                        {
                            lastTick = now;
                            onProgress?.Invoke(received, total);
                        }
                    }
                    await file.FlushAsync();
                }
                onProgress?.Invoke(received, total);
                if (mod.Size > 0 && received != mod.Size)
                    throw new IOException($"文件大小不匹配：期望 {mod.Size}，实际 {received}");
                var actualHash = await ComputeSha256Async(partPath);
                if (!string.Equals(actualHash, mod.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"SHA-256 校验失败：期望 {mod.Sha256}，实际 {actualHash}");
                File.Move(partPath, destination, true);
                Entry.Log($"downloaded and verified {mod.Id} {mod.Version} ({received} bytes)");
                return BuildApplyMod(mod, destination);
            }
            catch (Exception ex)
            {
                errors.Add($"{url}: {ex.Message}");
                Entry.Log($"download failed for {mod.Id} ({url}): {ex.Message}");
                DeleteQuietly(partPath);
            }
        }
        throw new UpdaterException($"下载 {mod.Id} {mod.Version} 失败。\n" + string.Join("\n", errors));
    }

    public async Task<ApplyMod> DownloadModFilesAsync(
        ManifestMod mod,
        string tagDir,
        IReadOnlyList<ManifestFile> files,
        Action<int, int, string, long, long>? onProgress)
    {
        var modStageDir = Path.Combine(tagDir, mod.Id);
        Directory.CreateDirectory(modStageDir);
        var appliedFiles = new List<ApplyFile>(files.Count);
        for (var i = 0; i < files.Count; i++)
        {
            var file = files[i];
            var destination = ResolveStagedPath(modStageDir, file.Path)
                ?? throw new UpdaterException($"{mod.Id} 的文件路径越界：{file.Path}");
            var parent = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);

            if (await MatchesFileAsync(destination, file.Size, file.Sha256))
            {
                Entry.Log($"reusing verified file {mod.Id}/{file.Path}");
                onProgress?.Invoke(i + 1, files.Count, file.Path, file.Size, file.Size);
            }
            else
            {
                await DownloadSingleFileAsync(mod, file, destination, i + 1, files.Count, onProgress);
            }

            appliedFiles.Add(new ApplyFile
            {
                SourcePath = destination,
                RelativePath = file.Path,
                Sha256 = file.Sha256,
                PreserveIfExists = mod.IsPreserved(file)
            });
        }

        return new ApplyMod
        {
            Id = mod.Id,
            Version = mod.Version,
            Mode = "files",
            TargetDir = Path.Combine(_modsDir, mod.Id),
            PreserveFiles = mod.PreserveFiles?.ToList() ?? new List<string>(),
            Files = appliedFiles
        };
    }

    async Task DownloadSingleFileAsync(
        ManifestMod mod,
        ManifestFile file,
        string destination,
        int fileIndex,
        int fileCount,
        Action<int, int, string, long, long>? onProgress)
    {
        var urls = new List<string>();
        foreach (var candidate in new[] { file.Url, file.FallbackUrl, file.GithubUrl })
        {
            if (!string.IsNullOrWhiteSpace(candidate) &&
                !urls.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            {
                urls.Add(candidate);
            }
        }
        if (urls.Count == 0) throw new UpdaterException($"{mod.Id} 文件 {file.Path} 缺少有效的下载地址。");

        var errors = new List<string>();
        var partPath = destination + ".part";
        using var handler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All, AllowAutoRedirect = true };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(_config.RequestTimeoutSeconds) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("GenshinUpdater/" + Entry.Version);

        foreach (var url in urls)
        {
            try
            {
                DeleteQuietly(partPath);
                Entry.Log($"downloading file {mod.Id}/{file.Path}: {url}");
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength ?? file.Size;
                long received;
                await using (var source = await response.Content.ReadAsStreamAsync())
                await using (var target = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                {
                    var buffer = new byte[81920];
                    received = 0;
                    var lastTick = System.Environment.TickCount;
                    int read;
                    while ((read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length))) > 0)
                    {
                        await target.WriteAsync(buffer.AsMemory(0, read));
                        received += read;
                        var now = System.Environment.TickCount;
                        if (now - lastTick >= 100 || (total > 0 && received >= total))
                        {
                            lastTick = now;
                            onProgress?.Invoke(fileIndex, fileCount, file.Path, received, total);
                        }
                    }
                    await target.FlushAsync();
                }
                onProgress?.Invoke(fileIndex, fileCount, file.Path, received, total);
                if (file.Size > 0 && received != file.Size)
                    throw new IOException($"文件大小不匹配：期望 {file.Size}，实际 {received}");
                var actualHash = await ComputeSha256Async(partPath);
                if (!string.Equals(actualHash, file.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"SHA-256 校验失败：期望 {file.Sha256}，实际 {actualHash}");
                File.Move(partPath, destination, true);
                Entry.Log($"downloaded and verified file {mod.Id}/{file.Path} ({received} bytes)");
                return;
            }
            catch (Exception ex)
            {
                errors.Add($"{url}: {ex.Message}");
                Entry.Log($"file download failed for {mod.Id}/{file.Path} ({url}): {ex.Message}");
                DeleteQuietly(partPath);
            }
        }
        throw new UpdaterException($"下载 {mod.Id} 文件 {file.Path} 失败。\n" + string.Join("\n", errors));
    }

    public string WriteApplyPlan(UpdaterManifest manifest, string tagDir, List<ApplyMod> mods, int gamePid)
    {
        Directory.CreateDirectory(_stagingDir);
        var plan = new ApplyPlan
        {
            SchemaVersion = 1,
            ReleaseTag = manifest.ReleaseTag,
            CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            GameDir = _gameDir,
            ModsDir = _modsDir,
            StagingDir = _stagingDir,
            StagingFilesDir = tagDir,
            GameExe = _gameExe,
            GamePid = gamePid,
            SteamAppId = _config.SteamAppId,
            SteamLaunch = DetectSteamLaunch(),
            Mods = mods
        };
        var planPath = Path.Combine(_stagingDir, "apply-plan.json");
        File.WriteAllText(planPath, JsonSerializer.Serialize(plan, JsonDefaults.Options), new UTF8Encoding(false));
        Entry.Log("apply plan written: " + planPath);
        return planPath;
    }

    public string EnsureApplyScript()
    {
        Directory.CreateDirectory(_stagingDir);
        var scriptPath = Path.Combine(_stagingDir, "apply-update.ps1");
        var assembly = typeof(UpdateService).Assembly;
        var resourceName = Array.Find(assembly.GetManifestResourceNames(),
            name => name.EndsWith("apply-update.ps1", StringComparison.OrdinalIgnoreCase));
        if (resourceName == null) throw new UpdaterException("缺少内置更新脚本资源。");
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new UpdaterException("无法读取内置更新脚本资源。");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var bytes = memory.ToArray();
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            File.WriteAllBytes(scriptPath, bytes[3..]);
        }
        else
        {
            File.WriteAllBytes(scriptPath, bytes);
        }
        return scriptPath;
    }

    public void LaunchApplier(string scriptPath, string planPath)
    {
        var startup = new ProcessStartInfo
        {
            FileName = ResolvePowerShell(),
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            WorkingDirectory = _gameDir
        };
        startup.ArgumentList.Add("-NoProfile");
        startup.ArgumentList.Add("-NonInteractive");
        startup.ArgumentList.Add("-ExecutionPolicy");
        startup.ArgumentList.Add("Bypass");
        startup.ArgumentList.Add("-WindowStyle");
        startup.ArgumentList.Add("Hidden");
        startup.ArgumentList.Add("-File");
        startup.ArgumentList.Add(scriptPath);
        startup.ArgumentList.Add("-PlanPath");
        startup.ArgumentList.Add(planPath);
        var process = Process.Start(startup) ?? throw new UpdaterException("无法启动外部更新脚本。");
        Entry.Log($"apply script launched pid={process.Id}");
    }

    ApplyMod BuildApplyMod(ManifestMod mod, string archivePath)
    {
        return new ApplyMod
        {
            Id = mod.Id,
            Version = mod.Version,
            Mode = "zip",
            ArchiveName = mod.ArchiveName,
            ArchivePath = archivePath,
            Sha256 = mod.Sha256,
            TargetDir = Path.Combine(_modsDir, mod.Id),
            PreserveFiles = mod.PreserveFiles?.ToList() ?? new List<string>()
        };
    }

    static string? ResolveStagedPath(string stageDir, string relativePath)
    {
        try
        {
            var root = Path.GetFullPath(stageDir);
            var full = Path.GetFullPath(Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            var prefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? full : null;
        }
        catch
        {
            return null;
        }
    }

    async Task<bool> MatchesFileAsync(string path, long expectedSize, string expectedSha256)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists) return false;
            if (expectedSize > 0 && info.Length != expectedSize) return false;
            var hash = await ComputeSha256Async(path);
            return string.Equals(hash, expectedSha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Entry.Log($"could not verify cached file {path}: {ex.Message}");
            return false;
        }
    }

    async Task<bool> MatchesAsync(string path, ManifestMod mod)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists) return false;
            if (mod.Size > 0 && info.Length != mod.Size) return false;
            var hash = await ComputeSha256Async(path);
            return string.Equals(hash, mod.Sha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Entry.Log($"could not verify cached archive {path}: {ex.Message}");
            return false;
        }
    }

    static Task<string> ComputeSha256Async(string path)
    {
        return Task.Run(() =>
        {
            using var stream = File.OpenRead(path);
            using var sha = SHA256.Create();
            return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
        });
    }

    static void DeleteQuietly(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch { }
    }

    string ResolveGameExe(string gameDir)
    {
        try
        {
            var exe = OS.GetExecutablePath();
            if (!string.IsNullOrEmpty(exe) && File.Exists(exe)) return exe;
        }
        catch { }
        return Path.Combine(gameDir, "SlayTheSpire2.exe");
    }

    bool DetectSteamLaunch()
    {
        try
        {
            foreach (var arg in OS.GetCmdlineArgs())
            {
                if (string.Equals(arg, "--force-steam=off", StringComparison.OrdinalIgnoreCase)) return false;
            }
            if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SteamAppId")) ||
                !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SteamGameId")))
            {
                return true;
            }
            var normalized = _gameDir.Replace('\\', '/');
            return normalized.Contains("/steamapps/common/", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    static string ResolvePowerShell()
    {
        try
        {
            var system = System.Environment.GetFolderPath(System.Environment.SpecialFolder.System);
            var windowsPowerShell = Path.Combine(system, "WindowsPowerShell", "v1.0", "powershell.exe");
            if (File.Exists(windowsPowerShell)) return windowsPowerShell;
        }
        catch { }
        return "powershell.exe";
    }
}
