using HarmonyLib;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using System.Runtime.CompilerServices;
namespace GeoMod;

[HarmonyPatch(typeof(RestSiteOption),nameof(RestSiteOption.Generate))]
internal static class TrialCamp
{
    // Keep the existing holder on older saves. New runs use a deterministic seat
    // because clients may receive different players' camp choices in different orders.
    internal static TrialSeal? Shared(Player p) =>
        p.RunState.Players.Select(x => x.GetRelic<TrialSeal>()).FirstOrDefault(x => x != null);
    internal static int Rank(Player p) => Shared(p)?.DisplayAmount ?? 0;
    internal static bool Eligible(Player p) => Rank(p) < 3;

    static void Postfix(Player __0, List<RestSiteOption> __result)
    {
        if (Eligible(__0) && !__result.Any(o => o is TrialOption))
            __result.Add(new TrialOption(__0));
    }
}

internal sealed class TrialOption(Player player) : ModRestSiteOptionTemplate(player)
{
    bool spent;
    public override string OptionId => "GEO_TRIAL";
    public override string CustomIconPath => "res://GeoMod/TrialSeal.ctex";
    public override bool IsEnabled => !spent && TrialCamp.Eligible(Owner);
    public override LocString Description => new("rest_site_ui", "OPTION_GEO_TRIAL.description" +
        Math.Min(3, 1 + TrialCamp.Rank(Owner)));
    public override async Task<bool> OnSelect()
    {
        if (!IsEnabled) return false;
        spent = true;
        if (TrialCamp.Shared(Owner) is { } seal) seal.Advance();
        else await RelicCmd.Obtain<TrialSeal>(Owner.RunState.Players.First());
        return true;
    }
}

[RegisterRelic(typeof(Seals))]
public sealed class TrialSeal() : SealBase(RelicRarity.Event)
{
    [SavedProperty] public int TrialRank { get; set; } = 1;
    public override bool ShowCounter => true;
    public override int DisplayAmount => Math.Clamp(TrialRank,1,3);
    internal void Advance()
    {
        TrialRank = Math.Min(3,DisplayAmount+1);
        InvokeDisplayAmountChanged();
    }

    // The game calls this once per recipient. Use that player's card pool and reward RNG.
    public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (room is not CombatRoom combat || !combat.Encounter.ShouldGiveRewards ||
            room.RoomType is not (RoomType.Monster or RoomType.Elite or RoomType.Boss) ||
            rewards.Count == 0 || player.Creature.IsDead) return false;

        int rank = DisplayAmount;
        int groups = rank == 1 ? 1 : 3;
        for (int i = 0; i < groups; i++)
        {
            var options = CardCreationOptions.ForRoom(player, RoomType.Monster)
                .WithFlags(CardCreationFlags.IsFromCombat);
            rewards.Add(new CardReward(options, 3, player));
        }
        if (rank >= 2) rewards.Add(new RelicReward(player));
        if (rank == 3)
        {
            rewards.Add(new PotionReward(player));
            int bonus = room.RoomType switch { RoomType.Boss => 100, RoomType.Elite => 60, _ => 30 };
            rewards.Add(new GoldReward(bonus, player));
        }
        return true;
    }

    static readonly ConditionalWeakTable<Creature,object> strengthened = new();
    public override async Task AfterCreatureAddedToCombat(Creature creature)
    {
        if (!creature.IsEnemy || !creature.IsAlive || strengthened.TryGetValue(creature,out _)) return;
        strengthened.Add(creature,new object());
        await CreatureCmd.GainMaxHp(creature,decimal.Ceiling(creature.MaxHp * .35m));
        if (DisplayAmount < 2) return;
        var ctx = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<StrengthPower>(ctx,creature,2,creature,null);
        await PowerCmd.Apply<PlatingPower>(ctx,creature,5,creature,null);
    }

    public override async Task BeforeCombatStartLate()
    {
        var battle = Owner.Creature.CombatState!;
        foreach (var enemy in battle.Enemies.ToArray()) await AfterCreatureAddedToCombat(enemy);
        if (DisplayAmount < 3) return;
        var source = battle.Enemies.FirstOrDefault(e => e.IsAlive);
        var ctx = new ThrowingPlayerChoiceContext();
        foreach (var p in Owner.RunState.Players.Where(p => p.Creature.IsAlive))
        {
            await PowerCmd.Apply<WeakPower>(ctx,p.Creature,1,source,null);
            await PowerCmd.Apply<VulnerablePower>(ctx,p.Creature,2,source,null);
        }
    }
}
