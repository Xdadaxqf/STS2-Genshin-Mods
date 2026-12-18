namespace GenshinUpdater;

internal sealed class PlannedMod
{
    public ManifestMod Manifest { get; init; } = null!;
    public string Reason { get; init; } = "";
    public string? LocalVersion { get; init; }
    public List<ManifestFile> FilesToDownload { get; init; } = new();
    public bool IsFileMode => Manifest.HasFiles;
    public int TotalFileCount => Manifest.Files?.Count ?? 0;
}

internal static class UpdatePlanner
{
    public static List<PlannedMod> Plan(UpdaterManifest manifest, string modsDir)
    {
        var planned = new List<PlannedMod>();
        foreach (var mod in manifest.Mods ?? new List<ManifestMod>())
        {
            var local = LocalMods.Read(modsDir, mod.Id);
            if (mod.HasFiles)
            {
                PlanFileMode(mod, local, modsDir, planned);
                continue;
            }

            if (!local.Installed)
            {
                if (mod.Required)
                {
                    planned.Add(new PlannedMod { Manifest = mod, Reason = "missing", LocalVersion = local.Version });
                    Entry.Log($"{mod.Id} is missing; required version {mod.Version}");
                }
                else
                {
                    Entry.Log($"{mod.Id} optional and not installed; skipping");
                }
                continue;
            }

            var compare = VersionComparer.Compare(local.Version, mod.Version);
            if (compare < 0)
            {
                planned.Add(new PlannedMod { Manifest = mod, Reason = "outdated", LocalVersion = local.Version });
                Entry.Log($"{mod.Id} outdated: local {local.Version} < manifest {mod.Version}");
            }
            else if (compare > 0)
            {
                Entry.Log($"{mod.Id} local {local.Version} is newer than manifest {mod.Version}; not downgrading");
            }
            else
            {
                Entry.Log($"{mod.Id} up to date ({local.Version})");
            }
        }
        return planned;
    }

    static void PlanFileMode(ManifestMod mod, LocalModInfo local, string modsDir, List<PlannedMod> planned)
    {
        if (!mod.Required && !local.HasDirectory)
        {
            Entry.Log($"{mod.Id} optional and not installed; skipping");
            return;
        }

        var toDownload = new List<ManifestFile>();
        foreach (var file in mod.Files!)
        {
            var localPath = LocalMods.ResolveModFilePath(modsDir, mod.Id, file.Path);
            if (localPath == null)
                throw new UpdaterException($"{mod.Id} 的文件路径越界：{file.Path}");
            var exists = File.Exists(localPath);
            if (mod.IsPreserved(file))
            {
                if (exists)
                {
                    Entry.Log($"skipping preserved file {mod.Id}/{file.Path}");
                    continue;
                }
                toDownload.Add(file);
                continue;
            }
            if (exists && LocalMods.FileMatches(localPath, file.Size, file.Sha256))
            {
                Entry.Log($"skipped unchanged file {file.Path}");
                continue;
            }
            toDownload.Add(file);
        }

        if (toDownload.Count == 0)
        {
            Entry.Log($"{mod.Id} file check passed ({mod.Version}); no update needed");
            return;
        }

        planned.Add(new PlannedMod
        {
            Manifest = mod,
            Reason = local.Installed ? "files" : "missing",
            LocalVersion = local.Version,
            FilesToDownload = toDownload
        });
        Entry.Log($"{mod.Id} needs {toDownload.Count}/{mod.Files!.Count} file(s): {string.Join(", ", toDownload.ConvertAll(f => f.Path))}");
    }
}
