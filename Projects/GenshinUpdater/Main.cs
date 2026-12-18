using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace GenshinUpdater;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    internal const string Version = "0.1.0";

    public static void Initialize()
    {
        try
        {
            if (ShouldBypass()) return;
            GD.Print($"[GenshinUpdater] initialized {Version}");
            Callable.From(() => Start()).CallDeferred();
        }
        catch (Exception ex)
        {
            GD.PrintErr("[GenshinUpdater] initialize failed: " + ex);
        }
    }

    static bool ShouldBypass()
    {
        if (DisplayServer.GetName() == "headless")
        {
            GD.Print("[GenshinUpdater] bypass: headless");
            return true;
        }
        if (System.Environment.GetEnvironmentVariable("GEO_SMOKE") == "1")
        {
            GD.Print("[GenshinUpdater] bypass: GEO_SMOKE=1");
            return true;
        }
        if (System.Environment.GetEnvironmentVariable("STS2_UPDATER_BYPASS") == "1")
        {
            GD.Print("[GenshinUpdater] bypass: STS2_UPDATER_BYPASS=1");
            return true;
        }
        return false;
    }

    static void Start()
    {
        try
        {
            if (Engine.GetMainLoop() is not SceneTree tree) return;
            var gameDir = GamePaths.ResolveGameDir();
            var modsDir = GamePaths.ModsDir(gameDir);
            var updaterDir = GamePaths.ResolveUpdaterDir(modsDir);
            var config = UpdaterConfig.Load(Path.Combine(updaterDir, "updater.json"));
            var service = new UpdateService(config, gameDir, modsDir);
            var overlay = new UpdaterOverlay();
            var controller = new UpdaterController(tree, overlay, service, modsDir);
            overlay.RetryRequested += controller.Retry;
            overlay.ExitRequested += () =>
            {
                GD.Print("[GenshinUpdater] exit requested by user");
                tree.Quit();
            };
            tree.Root.AddChild(overlay);
            controller.Start();
        }
        catch (Exception ex)
        {
            GD.PrintErr("[GenshinUpdater] startup failed: " + ex);
        }
    }

    internal static void Log(string message) => GD.Print("[GenshinUpdater] " + message);
}

internal static class GamePaths
{
    public static string ResolveGameDir()
    {
        var overrideDir = System.Environment.GetEnvironmentVariable("STS2_UPDATER_GAME_DIR");
        if (!string.IsNullOrWhiteSpace(overrideDir))
        {
            try { return Path.GetFullPath(overrideDir); } catch { }
        }
        try
        {
            var exe = OS.GetExecutablePath();
            if (!string.IsNullOrEmpty(exe))
            {
                var dir = Path.GetDirectoryName(exe);
                if (!string.IsNullOrEmpty(dir)) return Path.GetFullPath(dir);
            }
        }
        catch { }
        try
        {
            var process = System.Environment.ProcessPath;
            if (!string.IsNullOrEmpty(process))
            {
                var dir = Path.GetDirectoryName(process);
                if (!string.IsNullOrEmpty(dir)) return Path.GetFullPath(dir);
            }
        }
        catch { }
        return Directory.GetCurrentDirectory();
    }

    public static string ModsDir(string gameDir) => Path.Combine(gameDir, "mods");

    public static string ResolveUpdaterDir(string modsDir)
    {
        try
        {
            var location = typeof(Entry).Assembly.Location;
            if (!string.IsNullOrEmpty(location))
            {
                var dir = Path.GetDirectoryName(location);
                if (!string.IsNullOrEmpty(dir))
                {
                    if (File.Exists(Path.Combine(dir, "GenshinUpdater.json"))) return dir;
                    if (string.Equals(Path.GetFileName(dir), "GenshinUpdater", StringComparison.OrdinalIgnoreCase)) return dir;
                }
            }
        }
        catch { }
        return Path.Combine(modsDir, "GenshinUpdater");
    }
}

internal sealed class UpdaterException : Exception
{
    public UpdaterException(string message) : base(message) { }
}
