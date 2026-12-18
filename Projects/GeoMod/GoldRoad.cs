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
namespace GeoMod;

// A real, uniquely registered act (instead of cloning the previous act) so other
// mods cannot mistake the Golden House for their own act and override its rooms.
[RegisterAct]
public sealed class GoldenHouseAct : ModActTemplate
{
    public override int Index => -1;
    public override bool IsDefault => false;
    public override ActAssetProfile AssetProfile => ContentAssetProfiles.FromVanillaActId("glory");

    public override Color MapTraveledColor => new("1D1E2F");
    public override Color MapUntraveledColor => new("60717C");
    public override Color MapBgColor => new("819A97");
    public override string[] BgMusicOptions => ["event:/music/act3_a1_v1", "event:/music/act3_a2_v1"];
    public override string[] MusicBankPaths => ["res://banks/desktop/act3_a1.bank", "res://banks/desktop/act3_a2.bank"];
    public override string AmbientSfx => "event:/sfx/ambience/act3_ambience";
    protected override int NumberOfWeakEncounters => 2;
    protected override int BaseNumberOfRooms => 13;
    public override string ChestSpineSkinNameNormal => "act3";
    public override string ChestSpineSkinNameStroke => "act3_stroke";
    public override string ChestOpenSfx => "event:/sfx/ui/treasure/treasure_act3";

    public override IEnumerable<EncounterModel> BossDiscoveryOrder => [ModelDb.Encounter<DuelGold>()];
    public override IEnumerable<AncientEventModel> AllAncients => [];
    public override IEnumerable<EventModel> AllEvents => [];
    public override IEnumerable<EncounterModel> GenerateAllEncounters() => [ModelDb.Encounter<DuelGold>()];
    public override bool IsUnlocked(UnlockState unlockState) => true;
    public override IEnumerable<AncientEventModel> GetUnlockedAncients(UnlockState state) => [];
    protected override void ApplyActDiscoveryOrderModifications(UnlockState unlockState) { }
    public override MapPointTypeCounts GetMapPointTypes(Rng mapRng) =>
        new(MapPointTypeCounts.StandardRandomUnknownCount(mapRng) - 1, mapRng.NextInt(5, 7));
}

internal sealed class GoldMap : ActMap
{
    protected override MapPoint?[,] Grid { get; } = new MapPoint[7, 6];
    public override MapPoint StartingMapPoint { get; } = new(3, 0) { PointType = MapPointType.Ancient };
    public override MapPoint BossMapPoint { get; } = new(3, 6) { PointType = MapPointType.Boss };
    internal GoldMap()
    {
        MapPoint Make(int x, int y, MapPointType t) => Grid[x, y] = new MapPoint(x, y) { PointType = t };
        var first = Make(3, 1, MapPointType.Monster);
        startMapPoints.Add(first); StartingMapPoint.AddChildPoint(first);
        var elite = Make(3, 3, MapPointType.Elite);
        foreach (var p in new[] { Make(2, 2, MapPointType.Shop), Make(4, 2, MapPointType.Unknown) })
        {
            first.AddChildPoint(p); p.AddChildPoint(elite);
        }
        var vault = Make(3, 4, MapPointType.Unknown);
        var camp = Make(3, 5, MapPointType.RestSite);
        elite.AddChildPoint(vault); vault.AddChildPoint(camp); camp.AddChildPoint(BossMapPoint);
    }
}
internal static class GoldRoad
{
    internal static void Install()
    {
        var h = new Harmony("GeoMod.GoldenHouse");
        void Patch(Type t, string method, string prefix) => h.Patch(AccessTools.Method(t, method), prefix: new HarmonyMethod(typeof(GoldRoad), prefix));
        h.Patch(AccessTools.Method(typeof(MegaCrit.Sts2.Core.Nodes.Screens.Map.NBossMapPoint), "_Ready"), postfix: new HarmonyMethod(typeof(GoldRoad), nameof(Marker)));
        h.Patch(AccessTools.Method(typeof(NMapScreen), "SetMap"), prefix: new HarmonyMethod(typeof(GoldRoad), nameof(ResetStaleMapNodes)));
        Patch(typeof(RunManager), "EnterNextAct", nameof(Invite));
        Patch(typeof(ActModel), "CreateMap", nameof(Map));
        Patch(typeof(RunManager), "RollRoomTypeFor", nameof(Roll));
        Patch(typeof(RunManager), "CreateRoom", nameof(Room));
        Patch(typeof(ActModel), "get_Title", nameof(Title));
    }
    static void Marker(MegaCrit.Sts2.Core.Nodes.Screens.Map.NBossMapPoint __instance, EncounterModel ____bossEncounter)
    {
        if (____bossEncounter is not DuelGold) return;
        var container = __instance.GetNode<Node2D>("%SpriteContainer");
        __instance.GetNode<Node2D>("%SpineSprite").Hide();
        __instance.GetNode<TextureRect>("%PlaceholderImage").Hide();
        __instance.GetNode<TextureRect>("%PlaceholderOutline").Hide();
        var head = new Sprite2D { Texture = GoldRig.Art("forms"), RegionEnabled = true, RegionRect = new Rect2(950, 0, 263, 257), Scale = Vector2.One * .63f };
        container.AddChild(head);
    }
    static bool IsGoldAct(ActModel? act)
    {
        if (act is GoldenHouseAct) return true;
        if (act is not { IsMutable: true }) return false;
        try { return act.BossEncounter is DuelGold; }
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
            GD.Print("[GeoMod] map: cleared stale boss node");
        }
        if (SecondBossPointRef(__instance) is { } second && !GodotObject.IsInstanceValid(second))
        {
            SecondBossPointRef(__instance) = null;
            GD.Print("[GeoMod] map: cleared stale second boss node");
        }
        if (StartingPointRef(__instance) is { } start && !GodotObject.IsInstanceValid(start))
        {
            StartingPointRef(__instance) = null;
            GD.Print("[GeoMod] map: cleared stale starting node");
        }
    }
    static bool Active(RunState? s) => s is not null && s.CurrentActIndex >= 0 && s.CurrentActIndex < s.Acts.Count && s.Act.BossEncounter is DuelGold;
    internal static bool CanOfferInvitation(RunState? s) =>
        s is { Acts.Count: > 0 } && s.CurrentActIndex == s.Acts.Count - 1 && !IsGoldAct(s.Act)
        && s.Players.Any(p => p.Character is Warden) && s.GameMode.ToString() == "Standard";
    static bool Invite(RunManager __instance, ref Task __result)
    {
        var s = __instance.DebugOnlyGetState();
        if (bypass || !CanOfferInvitation(s) || s!.CurrentRoom?.RoomType != RoomType.Boss || DisplayServer.GetName() == "headless") return true;
        __result = Choose(__instance, s); return false;
    }
    [ThreadStatic] static bool bypass;
    internal static async Task<bool> Vote(RunManager rm, RunState s)
    {
        var sync = rm.PlayerChoiceSynchronizer;
        var votes = s.Players.Select(p => (p, id: sync.ReserveChoiceId(p))).ToArray();
        var mine = votes.Single(x => x.p == LocalContext.GetMe(s));
        var yes = await GoldChat.Ask();
        if (rm.DebugOnlyGetState() != s) return false;
        sync.SyncLocalChoice(mine.p, mine.id, PlayerChoiceResult.FromIndex(yes ? 1 : 0));
        foreach (var x in votes) if (x.p != mine.p) yes &= (await sync.WaitForRemoteChoice(x.p, x.id)).AsIndex() == 1;
        return yes;
    }
    static async Task Choose(RunManager rm, RunState s)
    {
        var yes = await Vote(rm, s);
        if (rm.DebugOnlyGetState() != s) return;
        if (yes) Append(s);
        Task next;
        try { bypass = true; next = rm.EnterNextAct(); } finally { bypass = false; }
        await next;
    }
    internal static GoldenHouseAct Append(RunState s)
    {
        var act = (GoldenHouseAct)ModelDb.Act<GoldenHouseAct>().ToMutable();
        act.SetRooms(new RoomSet { Ancient = s.Act.Ancient, Boss = ModelDb.Encounter<DuelGold>() });
        // Append only after every act currently in the run, including acts from
        // other mods, so the Golden House is always the final act.
        var acts = s.Acts.Where(a => !IsGoldAct(a)).Append((ActModel)act).ToList();
        AccessTools.Property(typeof(RunState), "Acts").SetValue(s, acts);
        return act;
    }
    static bool Title(ActModel __instance, ref LocString __result)
    {
        if (!IsGoldAct(__instance)) return true;
        __result = new LocString("acts", "GEO_GOLD.title"); return false;
    }
    static bool Map(RunState runState, ref ActMap __result)
    {
        if (!Active(runState)) return true;
        __result = new GoldMap(); return false;
    }
    static bool Roll(RunManager __instance, MapPointType pointType, ref RoomType __result)
    {
        if (!Active(__instance.DebugOnlyGetState()) || pointType != MapPointType.Unknown) return true;
        __result = RoomType.Event; return false;
    }
    static void Room(RunManager __instance, RoomType roomType, ref AbstractModel? model)
    {
        var s = __instance.DebugOnlyGetState();
        if (model != null || !Active(s)) return;
        model = roomType switch
        {
            RoomType.Monster => ModelDb.Encounter<MintGuard>().ToMutable(),
            RoomType.Elite => ModelDb.Encounter<DebtGate>().ToMutable(),
            RoomType.Boss => ModelDb.Encounter<DuelGold>().ToMutable(),
            RoomType.Event when s!.CurrentMapPoint?.coord.row == 2 => ModelDb.Event<NorthBank>(),
            RoomType.Event => ModelDb.Event<MintVault>(),
            _ => null
        };
    }
}
public abstract class GoldEncounter : ModEncounterTemplate, IModEncounterActValidity
{
    public override bool IsValidForAct(ActModel act) => false;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => AllPossibleMonsters.Select(m => (m.ToMutable(), (string?)null)).ToArray();
}
[RegisterGlobalEncounter]
public sealed class MintGuard : GoldEncounter
{
    public override RoomType RoomType => RoomType.Monster;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ThunderGuard>(), ModelDb.Monster<TideGuard>(), ModelDb.Monster<FlameGuard>()];
}
[RegisterGlobalEncounter]
public sealed class DebtGate : GoldEncounter
{
    public override RoomType RoomType => RoomType.Elite;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<DebtBlade>()];
}
[RegisterGlobalEncounter]
public sealed class DuelGold : GoldEncounter
{
    public override RoomType RoomType => RoomType.Boss;
    public override string BossNodePath => ModelDb.Encounter<MegaCrit.Sts2.Core.Models.Encounters.AeonglassBoss>().BossNodePath;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Childe>()];
}
public abstract partial class HeartLogic
{
    [SavedProperty] public int MintIntel { get; set; }
    [SavedProperty] public int MintLoan { get; set; }
    [SavedProperty] public int MintDeals { get; set; }
    [SavedProperty] public int MintDebt { get; set; }
    internal async Task TryEcho(PlayerChoiceContext c, int phase) { if (s.Pillars >= s.Cap && s.EchoPhase != phase) { s.EchoPhase = phase; await Bless(c, 2); } }
    internal async Task Bless(PlayerChoiceContext c, int kind)
    {
        if (kind == 1) Shield(16);
        if (kind == 2) await Pulse(c, 1);
        if (kind == 3) Charge(20);
        Refresh();
    }
}
public abstract class GoldVisit : ModEventTemplate
{
    public override bool IsAllowed(IRunState runState) => false;
    public override bool IsShared => false;
    public override string CustomInitialPortraitPath => "res://GeoMod/"+GetType().Name+".ctex";
    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var p = Owner!; var heart = HeartLogic.Find(p);
        EventOption Option(string id, Func<Task> action) => new(this, async () => { if (IsFinished) return; await action(); SetEventFinished(PageDescription(id)); }, InitialOptionKey(id), []);
        if (heart == null) return [Option("REST", () => CreatureCmd.Heal(p.Creature, 12)), Option("GOLD", () => PlayerCmd.GainGold(75, p))];
        var choices = new List<EventOption>();
        for (int i = 1; i <= 3; i++)
        {
            int n = i;
            choices.Add(Option("P" + n, () => { if (this is NorthBank) heart.MintIntel = n; else heart.MintLoan = n; return Task.CompletedTask; }));
        }
        if (this is NorthBank && heart.MintDeals >= 10 && heart.MintDebt == 0) choices.Add(Option("CERT", () => { heart.MintIntel = 4; return Task.CompletedTask; }));
        if (heart.MintDebt == 1)
        {
            var bills = new List<EventOption>();
            EventOption Bill(string key, int result, int price) => new(this, async () =>
            {
                if (heart.MintDebt != 1 || p.Gold < price) return;
                heart.MintDebt = result;
                if (price > 0) await PlayerCmd.LoseGold(price, p);
                if (price < 0) { await PlayerCmd.GainGold(-price, p); await CreatureCmd.Heal(p.Creature, 15); }
                SetEventState(PageDescription(key), choices);
            }, InitialOptionKey(key), []);
            if (p.Gold >= 200) bills.Add(Bill("PAY", 2, 200));
            bills.Add(Bill("FIGHT", 3, 0));
            if (heart.MintDeals >= 10) bills.Add(Bill("SEAL", 4, 0));
            bills.Add(Bill("MORE", 5, -150));
            return bills;
        }
        return choices;
    }
}
[RegisterSharedEvent] public sealed class NorthBank : GoldVisit { }
[RegisterSharedEvent] public sealed class MintVault : GoldVisit { }

