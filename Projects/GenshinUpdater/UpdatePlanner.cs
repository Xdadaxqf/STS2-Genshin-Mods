namespace GenshinUpdater;

internal sealed class PlannedMod
{
    public ManifestMod Manifest { get; init; } = null!;
    public string Reason { get; init; } = "";
    public string? LocalVersion { get; init; }
}

internal static class UpdatePlanner
{
    public static List<PlannedMod> Plan(UpdaterManifest manifest, string modsDir)
    {
        var planned = new List<PlannedMod>();
        foreach (var mod in manifest.Mods ?? new List<ManifestMod>())
        {
            var local = LocalMods.Read(modsDir, mod.Id);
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
}
