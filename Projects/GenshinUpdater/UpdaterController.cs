using Godot;

namespace GenshinUpdater;

internal sealed class UpdaterController
{
    readonly SceneTree _tree;
    readonly UpdaterOverlay _overlay;
    readonly UpdateService _service;
    readonly string _modsDir;
    bool _running;

    public UpdaterController(SceneTree tree, UpdaterOverlay overlay, UpdateService service, string modsDir)
    {
        _tree = tree;
        _overlay = overlay;
        _service = service;
        _modsDir = modsDir;
    }

    public void Start() => _ = RunAsync();

    public void Retry()
    {
        if (_running) return;
        _ = RunAsync();
    }

    async Task RunAsync()
    {
        if (_running) return;
        _running = true;
        try
        {
            _overlay.BeginChecking("正在获取更新清单…");
            var manifest = await _service.FetchManifestAsync();

            _overlay.SetStatus("正在校验本地模组版本…");
            var planned = UpdatePlanner.Plan(manifest, _modsDir);
            if (planned.Count == 0)
            {
                Entry.Log("all managed mods are up to date; unlocking");
                _overlay.SetStatus("所有模组均为最新版本");
                await Task.Delay(350);
                _overlay.CloseOverlay();
                return;
            }

            var tagDir = _service.GetTagDir(manifest);
            var downloaded = new List<ApplyMod>();
            for (var i = 0; i < planned.Count; i++)
            {
                var item = planned[i];
                var mod = item.Manifest;
                var index = i;
                _overlay.SetStatus($"正在下载并校验 {mod.DisplayName}（{mod.Version}）  [{index + 1}/{planned.Count}]");
                ApplyMod result;
                if (item.IsFileMode)
                {
                    var changedFiles = item.FilesToDownload;
                    _overlay.SetDetail(item.Reason == "missing"
                        ? $"本地未安装该必需模组，正在自动安装（{changedFiles.Count}/{item.TotalFileCount} 个文件）。"
                        : $"本地版本 {item.LocalVersion ?? "未知"}，增量更新 {changedFiles.Count} 个文件，其余文件保持不变。");
                    _overlay.ShowProgress($"{mod.Id}  0%", 0);

                    var lastPercent = -1L;
                    var lastFileIndex = -1;
                    result = await _service.DownloadModFilesAsync(mod, tagDir, changedFiles, (fileIndex, fileCount, fileName, received, total) =>
                    {
                        if (fileIndex != lastFileIndex)
                        {
                            lastFileIndex = fileIndex;
                            lastPercent = -1;
                        }
                        var displayName = Path.GetFileName(fileName);
                        if (total <= 0)
                        {
                            _overlay.ShowProgress($"正在下载 {mod.Id} ({fileIndex}/{fileCount} 文件: {displayName}) {FormatBytes(received)}", 0);
                            return;
                        }
                        var percent = Math.Min(100.0, received * 100.0 / total);
                        var whole = (long)percent;
                        if (whole == lastPercent && received < total) return;
                        lastPercent = whole;
                        _overlay.ShowProgress(
                            $"正在下载 {mod.Id} ({fileIndex}/{fileCount} 文件: {displayName}) {percent:0}%",
                            percent);
                    });
                }
                else
                {
                    _overlay.SetDetail(item.Reason == "missing"
                        ? "本地未安装该必需模组，正在自动安装。"
                        : $"本地版本 {item.LocalVersion}，将更新到 {mod.Version}。");
                    _overlay.ShowProgress($"{mod.Id}  0%", 0);

                    var lastPercent = -1L;
                    result = await _service.DownloadAndVerifyAsync(mod, tagDir, (received, total) =>
                    {
                        if (total <= 0)
                        {
                            _overlay.ShowProgress($"{mod.Id}  {FormatBytes(received)}", 0);
                            return;
                        }
                        var percent = Math.Min(100.0, received * 100.0 / total);
                        var whole = (long)percent;
                        if (whole == lastPercent && received < total) return;
                        lastPercent = whole;
                        _overlay.ShowProgress(
                            $"{mod.Id}  {FormatBytes(received)} / {FormatBytes(total)}  {percent:0}%",
                            percent);
                    });
                }
                downloaded.Add(result);
            }

            _overlay.ShowBuildingPlan();
            var planPath = _service.WriteApplyPlan(manifest, tagDir, downloaded, System.Environment.ProcessId);
            var scriptPath = _service.EnsureApplyScript();
            _service.LaunchApplier(scriptPath, planPath);
            _overlay.ShowLaunching();
            await Task.Delay(900);
            Entry.Log("quitting game for external apply");
            _tree.Quit();
        }
        catch (Exception ex)
        {
            GD.PrintErr("[GenshinUpdater] update failed: " + ex);
            if (GodotObject.IsInstanceValid(_overlay))
            {
                _overlay.ShowError(ex is UpdaterException ? ex.Message : "更新过程中发生错误：" + ex.Message);
            }
        }
        finally
        {
            _running = false;
        }
    }

    static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.0} KB";
        return $"{bytes / (1024.0 * 1024.0):0.0} MB";
    }
}
