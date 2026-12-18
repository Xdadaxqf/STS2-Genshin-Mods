using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
namespace RaidenMod;

// A real, uniquely registered act (instead of cloning the previous act) so other
// mods cannot mistake the Dream Court for their own act and override its rooms.
[RegisterAct]
public sealed class DreamCourtAct : ModActTemplate
{
    public override int Index => -1;
    public override bool IsDefault => false;
    public override ActAssetProfile AssetProfile => ContentAssetProfiles.FromVanillaActId("glory");

    public override Color MapTraveledColor => new("1D1E2F");
    public override Color MapUntraveledColor => new("60717C");
    public override Color MapBgColor => new("9483B9");
    public override string[] BgMusicOptions => ["event:/music/act3_a1_v1", "event:/music/act3_a2_v1"];
    public override string[] MusicBankPaths => ["res://banks/desktop/act3_a1.bank", "res://banks/desktop/act3_a2.bank"];
    public override string AmbientSfx => "event:/sfx/ambience/act3_ambience";
    protected override int NumberOfWeakEncounters => 2;
    protected override int BaseNumberOfRooms => 13;
    public override string ChestSpineSkinNameNormal => "act3";
    public override string ChestSpineSkinNameStroke => "act3_stroke";
    public override string ChestOpenSfx => "event:/sfx/ui/treasure/treasure_act3";

    public override IEnumerable<EncounterModel> BossDiscoveryOrder => [ModelDb.Encounter<DreamDuel>()];
    public override IEnumerable<AncientEventModel> AllAncients => [];
    public override IEnumerable<EventModel> AllEvents => [];
    public override IEnumerable<EncounterModel> GenerateAllEncounters() => [ModelDb.Encounter<DreamDuel>()];
    public override bool IsUnlocked(UnlockState unlockState) => true;
    public override IEnumerable<AncientEventModel> GetUnlockedAncients(UnlockState state) => [];
    protected override void ApplyActDiscoveryOrderModifications(UnlockState unlockState) { }
    public override MapPointTypeCounts GetMapPointTypes(Rng mapRng) =>
        new(MapPointTypeCounts.StandardRandomUnknownCount(mapRng) - 1, mapRng.NextInt(5, 7));
}

internal sealed class DreamMap : ActMap
{
    protected override MapPoint?[,] Grid { get; } = new MapPoint[7, 2];
    public override MapPoint StartingMapPoint { get; } = new(3, 0) { PointType = MapPointType.Ancient };
    public override MapPoint BossMapPoint { get; } = new(3, 2) { PointType = MapPointType.Boss };
    internal DreamMap()
    {
        MapPoint Make(int x, int y, MapPointType t) => Grid[x, y] = new MapPoint(x, y) { PointType = t };
        var camp = Make(3, 1, MapPointType.RestSite);
        startMapPoints.Add(camp); StartingMapPoint.AddChildPoint(camp); camp.AddChildPoint(BossMapPoint);
    }
}
internal static class DreamRoad
{
    internal static void Install()
    {
        var h = new Harmony("RaidenMod.DreamCourt");
        void Patch(Type t, string method, string prefix) => h.Patch(AccessTools.Method(t, method), prefix: new HarmonyMethod(typeof(DreamRoad), prefix));
        h.Patch(AccessTools.Method(typeof(NMapScreen), "SetMap"), prefix: new HarmonyMethod(typeof(DreamRoad), nameof(ResetStaleMapNodes)));
        h.Patch(AccessTools.Method(typeof(RunManager), "EnterNextAct"), prefix: new HarmonyMethod(typeof(DreamRoad), nameof(ExtendRun)) { priority = Priority.First, before = ["GeoMod.GoldenHouse"] });
        Patch(typeof(ActModel), "CreateMap", nameof(Map));
        Patch(typeof(RunManager), "CreateRoom", nameof(Room));
        Patch(typeof(ActModel), "get_Title", nameof(Title));
    }
    static bool IsDreamAct(ActModel? act)
    {
        if (act is DreamCourtAct) return true;
        if (act is not { IsMutable: true }) return false;
        try { return act.BossEncounter is DreamDuel; }
        catch (InvalidOperationException) { return false; }
    }
    static readonly AccessTools.FieldRef<NMapScreen, NBossMapPoint?> BossPointRef = AccessTools.FieldRefAccess<NMapScreen, NBossMapPoint?>("_bossPointNode");
    static readonly AccessTools.FieldRef<NMapScreen, NBossMapPoint?> SecondBossPointRef = AccessTools.FieldRefAccess<NMapScreen, NBossMapPoint?>("_secondBossPointNode");
    static readonly AccessTools.FieldRef<NMapScreen, NMapPoint?> StartingPointRef = AccessTools.FieldRefAccess<NMapScreen, NMapPoint?>("_startingPointNode");
    // A10 gives the third act a second boss node, while another mod's extra act
    // may not have one. Vanilla leaves the old field pointing at a freed node;
    // clear such stale references before SetMap calls QueueFreeSafely on them.
    internal static void ResetStaleMapNodes(NMapScreen __instance)
    {
        if (BossPointRef(__instance) is { } boss && !GodotObject.IsInstanceValid(boss))
        {
            BossPointRef(__instance) = null;
            GD.Print("[RaidenMod] map: cleared stale boss node");
        }
        if (SecondBossPointRef(__instance) is { } second && !GodotObject.IsInstanceValid(second))
        {
            SecondBossPointRef(__instance) = null;
            GD.Print("[RaidenMod] map: cleared stale second boss node");
        }
        if (StartingPointRef(__instance) is { } start && !GodotObject.IsInstanceValid(start))
        {
            StartingPointRef(__instance) = null;
            GD.Print("[RaidenMod] map: cleared stale starting node");
        }
    }
    static bool Active(RunState? s) => s is not null && s.CurrentActIndex >= 0 && s.CurrentActIndex < s.Acts.Count && s.Act is DreamCourtAct;
    internal static bool ShouldAppend(RunState? s) =>
        s is { Acts.Count: > 0 } && s.CurrentActIndex == s.Acts.Count - 1 && !s.Acts.Any(IsDreamAct)
        && s.GameMode.ToString() == "Standard";
    static void ExtendRun(RunManager __instance)
    {
        var run = __instance.DebugOnlyGetState();
        if (ShouldAppend(run) && run!.CurrentRoom?.RoomType == RoomType.Boss) Append(run);
    }
    internal static DreamCourtAct Append(RunState s)
    {
        var act = (DreamCourtAct)ModelDb.Act<DreamCourtAct>().ToMutable();
        // A restored multiplayer act can have a boss but no Ancient. Never read
        // that throwing property. Resolve the same canonical model on every peer.
        var ancient = ModelDb.AllSharedAncients.OrderBy(a => a.Id.Entry, StringComparer.Ordinal).First();
        act.SetRooms(new RoomSet { Ancient = ancient, Boss = ModelDb.Encounter<DreamDuel>() });
        var acts = s.Acts.Append((ActModel)act).ToList();
        AccessTools.Property(typeof(RunState), "Acts").SetValue(s, acts);
        return act;
    }
    static bool Title(ActModel __instance, ref LocString __result)
    {
        if (!IsDreamAct(__instance)) return true;
        __result = new LocString("acts", "RAIDEN_DREAM.title"); return false;
    }
    static bool Map(RunState runState, ref ActMap __result)
    {
        if (!Active(runState)) return true;
        __result = new DreamMap(); return false;
    }
    static void Room(RunManager __instance, RoomType roomType, ref AbstractModel? model)
    {
        var s = __instance.DebugOnlyGetState();
        if (model != null || !Active(s)) return;
        if (roomType == RoomType.Boss) model = ModelDb.Encounter<DreamDuel>().ToMutable();
    }
}
public abstract class DreamEncounter : ModEncounterTemplate, IModEncounterActValidity
{
    public override bool IsValidForAct(ActModel act) => false;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => AllPossibleMonsters.Select(m => (m.ToMutable(), (string?)null)).ToArray();
}
[RegisterGlobalEncounter]
public sealed class DreamDuel : DreamEncounter
{
    public override RoomType RoomType => RoomType.Boss;
    public override string BossNodePath => ModelDb.Encounter<MegaCrit.Sts2.Core.Models.Encounters.AeonglassBoss>().BossNodePath;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<DreamShogun>()];
}
