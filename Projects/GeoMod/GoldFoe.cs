using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
using Godot;
namespace GeoMod;
[RegisterMonster] public sealed class FlameGuard() : GoldFoe(0, 110);
[RegisterMonster] public sealed class TideGuard() : GoldFoe(1, 135);
[RegisterMonster] public sealed class ThunderGuard() : GoldFoe(2, 175);
[RegisterMonster] public sealed class DebtBlade() : GoldFoe(3, 430);
[RegisterMonster] public sealed class Childe() : GoldFoe(4, 330);
public abstract class GoldFoe(int role, int hp) : ModMonsterTemplate
{
    public override int MinInitialHp => hp;
    public override int MaxInitialHp => hp;
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Where(x => x != VisualsPath); public override bool HasDeathSfx => false;
    public override bool ShouldShowInCompendium => false;
    protected override NCreatureVisuals? TryCreateCreatureVisuals() => GoldRig.Create(role);
    protected override ModAnimStateMachine? SetupCustomCombatAnimationStateMachine(Node root, MonsterModel m) => GoldRig.Bind(root);
    internal int Phase; internal int BladeCount => blades;
    internal bool Changing { get; private set; }
    internal bool Charging => charging;
    bool opening;
    bool Debt(int n) => Hearts.Any(h => h.MintDebt == n);
    public override bool IsInteractable => !Changing;
    public override bool ShouldAllowHitting(Creature target) => target != Creature || !Changing;
    public override bool ShouldAllowTargeting(Creature target) => target != Creature || !Changing;
    public override bool TryModifyPowerAmountReceived(PowerModel power, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        var blocked = target == Creature && Changing && amount > 0;
        modifiedAmount = blocked ? 0 : amount; return blocked;
    }
    void LockView(bool locked)
    {
        var n = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(Creature);
        if (n == null) return;
        n.SetIsInteractable(!locked, true); n.IntentContainer.Visible = !locked;
        if (locked) n.GetNode<Control>("%HealthBar").Hide();
    }
    public override async Task BeforeSideTurnStart(PlayerChoiceContext c, CombatSide side, IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (side != CombatSide.Player || role != 4 || Creature.IsDead) return;
        if (Changing)
        {
            Phase++;
            int hpNew = (int)Math.Round((Phase == 1 ? 400 : 650) * Math.Max(1f, (float)scaleHp / hp));
            await CreatureCmd.SetMaxAndCurrentHp(Creature, hpNew);
            Changing = false; LockView(false);
            if (Debt(5)) await PowerCmd.Apply<StrengthPower>(c, Creature, 2, Creature, null);
            foreach (var h in Hearts.ToArray())
            {
                if (h.MintLoan == 1) await h.Bless(c, 1);
                if (Phase == 1 && h.MintDebt == 3 && !h.Owner.Creature.IsDead) { await CreatureCmd.Heal(h.Owner.Creature, 25); await h.Bless(c, 3); }
            }
            if (Phase == 2) await Summon(c);
            Refresh();
        }
        else if (!opening)
        {
            opening = true; scaleHp = Creature.MaxHp;
            if (Debt(3)) await CreatureCmd.SetMaxAndCurrentHp(Creature, scaleHp + 80);
            if (Debt(2)) { await PowerCmd.Apply<WeakPower>(c, Creature, 2, Creature, null); await PowerCmd.Apply<VulnerablePower>(c, Creature, 2, Creature, null); }
            if (Debt(5)) await PowerCmd.Apply<StrengthPower>(c, Creature, 2, Creature, null);
        }
    }
    int mark, cards, blades, aim, progress, scaleHp;
    bool charging, bonus, certificate, loanUsed;
    CardModel? lastBlade;
    int pulseId, lastPulse = -1;
    internal string Move => NextMove.Id;
    IEnumerable<HeartLogic> Hearts => Creature.CombatState!.RunState.Players.Select(HeartLogic.Find).OfType<HeartLogic>();
    bool Intel(int n) => Hearts.Any(h => h.MintIntel == n);
    internal static int WhaleLimit(int players, bool seal) =>
        (seal ? 90 : 120) + Math.Max(0, players - 1) * (seal ? 55 : 75);
    int chargeLimit, wave;
    int Limit => chargeLimit;
    async Task Summon(PlayerChoiceContext c)
    {
        // Freeze the threshold for the telegraphed window. A death mid-turn cannot shift it.
        chargeLimit = WhaleLimit(Creature.CombatState!.RunState.Players.Count(p => !p.Creature.IsDead), Intel(3));
        charging = true; bonus = false; progress = 0;
        var states = MoveStateMachine!.States;
        // The same recovery follows a hit, a contract cancellation or a successful interrupt.
        var recovery = states[wave % 2 == 0 ? "LAND" : "CHAIN"];
        ((MoveState)states["WHALE"]).FollowUpState = recovery;
        ((MoveState)states["BREAK"]).FollowUpState = recovery;
        ((MoveState)states["LAND"]).FollowUpState = states[wave % 4 == 0 ? "WEAVE" : "CUT"];
        wave++;
        if (!loanUsed) { loanUsed = true; foreach (var h in Hearts.Where(x => x.MintLoan == 3)) await h.Bless(c, 3); }
        GoldChat.Say(Creature, "听见潮声了吗？");
    }
    int Interval => Intel(2) ? 6 : 4;
    Creature? Zhongli => Creature.CombatState?.RunState.Players
        .Where(p => p.Character is Warden && !p.Creature.IsDead)
        .OrderByDescending(p => MegaCrit.Sts2.Core.Context.LocalContext.IsMe(p))
        .Select(p => p.Creature).FirstOrDefault();
    internal (string key, int? value, string note)[] States()
    {
        if (Changing) return [("MintPhase", null, Phase == 0 ? "即将进入邪眼解放。" : "即将进入魔王武装。")];
        switch (role)
        {
            case 0:
                if (Move == "MISS") return [("MintMiss", null, "")];
                return [("MintAim", Move == "SHOT" ? Math.Max(0, 32 - aim) : null, Move == "SHOT" ? $"还需造成 {Math.Max(0, 32 - aim)} 点生命伤害。" : "数值表示瞄准期间还需造成的伤害。")];
            case 1: return [("MintMedic", null, Move == "HEAL" ? "本次行动将优先救援伤员。" : "")];
            case 2: return Move == "DENT" ? [("MintDent", null, "")] : [("MintMaul", null, Move == "HAMMER" ? $"当前格挡 {Creature.Block} 点。" : "")];
            case 3:
                return Move == "EXPOSE" || blades == 0 && Move is "HIDE" or "CLAIM" ?
                [("MintOpen", null, "")] : [("MintBlade", blades > 0 ? blades : null, $"当前有 {blades} 把赤刃。")];
        }
        if (Phase == 0) return [("MintFlow", mark > 0 ? mark : null, $"断流 {mark}/{(Intel(1) ? 3 : 5)} 层。")];
        if (Phase == 1) return [("MintVolt", mark > 0 ? mark : null, $"雷极 {mark}/6 层，出牌进度 {cards}/{Interval}。")];
        var armor = ("MintArmor", (int?)null, "");
        if (charging)
        {
            var left = Math.Max(0, Limit - progress);
            var note = $"打断进度 {progress}/{Limit}，还差 {left} 点。\n" + (bonus ? "已计入岩脊共鸣的15点进度。" : "拥有至少3根岩脊时，首次共鸣额外提供15点进度。");
            if (!certificate && (Intel(4) || Debt(4))) note += "\n契约凭证可自动抵消本次未打断的攻击。";
            return [armor, ("MintWhale", left, note)];
        }
        if (Move == "BREAK") return [armor, ("MintBreak", null, "")];
        return [armor];
    }
    BadgeRow? row, guard;
    NPowerContainer? phaseBar;
    void Status(NCreature n)
    {
        var hp = n.GetNodeOrNull<Control>("%HealthBar");
        if (hp?.GetNodeOrNull<NPowerContainer>("%PowerContainer") is not { } bar) return;
        if (row == null || !row.Attached(bar)) row = new BadgeRow(bar);
        if (Changing)
        {
            row.DisplayStates();
            // HealthBar is hidden during the invulnerable interval. Keep only the
            // status icon at the same position, without restoring the hitbox.
            if (!GodotObject.IsInstanceValid(phaseBar) || phaseBar!.GetParent() != n)
            {
                phaseBar = new NPowerContainer { Name = "MintPhaseRow", MouseFilter = Control.MouseFilterEnum.Ignore };
                n.AddChild(phaseBar); guard = new BadgeRow(phaseBar);
            }
            phaseBar.Size = bar.Size;
            phaseBar.GlobalPosition = bar.GlobalPosition;
            phaseBar.Show(); guard!.DisplayStates(States());
        }
        else
        {
            if (GodotObject.IsInstanceValid(phaseBar)) phaseBar!.Hide();
            row.DisplayStates(States());
        }
    }
    GoldRig? Rig => GoldRig.Find(MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(Creature)?.Visuals);
    void Refresh() { if (MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(Creature) is not { } n) return; GoldRig.Find(n.Visuals)?.Show(this); Status(n); }
    void Switch(string id)
    {
        if (MoveStateMachine?.States.TryGetValue(id, out var st) == true) SetMoveImmediate((MoveState)st, true);
        Refresh();
    }
    internal void Pulse(int count)
    {
        pulseId++;
        if (charging && !bonus && count >= 3) { bonus = true; Progress(15); }
    }
    void Progress(int n)
    {
        if (!charging) return; progress += n;
        if (progress >= Limit) { charging = false; Switch("BREAK"); GoldChat.Say(Creature, "好一招！痛快！"); }
        Refresh();
    }
    bool greeted;
    public override Task AfterAddedToRoom()
    {
        if (role == 4) scaleHp = Creature.MaxHp;

        Refresh(); return Task.CompletedTask;
    }
    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            if (!greeted && role >= 3) { greeted = true; GoldChat.Say(Creature, role == 3 ? "破了三刃，我便让路。" : "钟离先生，接招吧！"); }
            if (role == 3 && blades == 0 && Move == "CLAIM") Switch("EXPOSE");
            if (role == 4 && !Creature.IsDead)
            {
                foreach (var h in Hearts.Where(h => h.MintLoan == 2)) await h.TryEcho(new ThrowingPlayerChoiceContext(), Phase);
            }
        }
        Refresh();
    }
    public override Task AfterCardPlayed(PlayerChoiceContext c, CardPlay play)
    {
        lastBlade = null;
        if (!Changing && role == 4 && Phase == 1 && ++cards >= Interval) { cards = 0; mark = Math.Min(6, mark + 1); }
        if (charging && play.Card is Meteor && Creature.HasPower<Petrified>()) Progress(Limit);
        Refresh(); return Task.CompletedTask;
    }
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? card, DamagePreviewTiming timing)
     => target == Creature && Changing ? 0 : amount;
    public override Task AfterDamageReceived(PlayerChoiceContext c, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? card)
    {
        if (target != Creature || target.IsDead) return Task.CompletedTask;
        int n = result.UnblockedDamage;
        if (role == 2 && Move == "HAMMER" && target.Block == 0) Switch("DENT");
        if (n > 0)
        {
            if (role == 0 && Move == "SHOT" && (aim += n) >= 32) Switch("MISS");
            if (role == 3 && blades > 0)
            {
                bool valid = card != null ? lastBlade != card : props != ValueProp.Unpowered || lastPulse != pulseId;
                if (n >= 60) blades = 0; else if (valid) blades--;
                if (card != null) lastBlade = card; else lastPulse = pulseId;
                if (blades == 0 && Move == "CLAIM") Switch("EXPOSE");
            }
            Progress(n);
        }
        Refresh(); return Task.CompletedTask;
    }
    public override bool ShouldDie(Creature creature) => creature != Creature || role != 4 || Phase >= 2;
    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Creature || role != 4 || Phase >= 2) return;
        if (Changing) { await CreatureCmd.SetCurrentHp(Creature, 1); return; }
        Changing = true; mark = cards = 0;
        LockView(true);
        await CreatureCmd.SetCurrentHp(Creature, 1);
        foreach (var p in Creature.Powers.ToArray()) if (p.Type == MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff || p is StrengthPower) await PowerCmd.Remove(p);
        Switch(Phase == 0 ? "MASK" : "ARMOR"); LockView(true);
        GoldChat.Say(Creature, Phase == 0 ? "看好了，邪眼解放！" : "魔王武装，解放！");
        Rig?.Act(EnemyScore.Make(Phase == 0 ? "MASK" : "ARMOR"), null);
        await GoldFx.Cue(Creature, null, Phase == 0 ? "MASK" : "ARMOR", Phase);
        LockView(true);
    }
    public override async Task AfterSideTurnEnd(PlayerChoiceContext c, CombatSide side, IEnumerable<Creature> participants)
    {

        if (!Changing && role == 4 && Phase == 2 && side == CombatSide.Enemy && !Creature.IsDead)
            await CreatureCmd.SetCurrentHp(Creature, Math.Max(0, Creature.CurrentHp - 5));
    }
    public override Task BeforeDeath(Creature creature)
    {
        if (creature == Creature && role == 4 && Phase == 2) GoldChat.Say(Zhongli, "明日的茶，我请。");
        return Task.CompletedTask;
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var list = new List<MoveState>();
        void Add(string id, string next, AbstractIntent intent) => list.Add(new(id, t => Act(id, t), intent) { FollowUpStateId = next });
        void Hit(string id, string next, int n, int times = 1) => Add(id, next, times == 1 ? new SingleAttackIntent(n) : new MultiAttackIntent(n, times));
        void Wait(string id, string next) => Add(id, next, new BuffIntent());
        void Def(string id, string next) => Add(id, next, new DefendIntent());
        switch (role)
        {
            case 0: Wait("AIM", "SHOT"); Hit("SHOT", "LOAD", 31); Wait("MISS", "LOAD"); Def("LOAD", "AIM"); break;
            case 1: Def("COVER", "HEAL"); Wait("HEAL", "WATER"); Hit("WATER", "COVER", 18); break;
            case 2: Hit("SWEEP", "LIFT", 19); Def("LIFT", "HAMMER"); Hit("HAMMER", "SWEEP", 40); Hit("DENT", "SWEEP", 16); break;
            case 3: Hit("IGNITE", "HIDE", 22); Def("HIDE", "CLAIM"); Add("CLAIM", "SLASH", new MultiAttackIntent(12, () => 1 + blades)); Wait("EXPOSE", "SLASH"); Hit("SLASH", "IGNITE", 32); break;
            default:
                Add("TWIN", "FLASH", new FlowIntent(10, 2, () => mark)); Add("FLASH", "VEIL", new SingleAttackIntent(() => 22 + mark));
                Def("VEIL", "SURGE"); Add("SURGE", "BURST", new FlowIntent(8, 4, () => mark)); Add("BURST", "TWIN", new SingleAttackIntent(() => 30 + 5 * mark));
                Wait("MASK", "EDGE"); Hit("EDGE", "RUSH", 14, 2); Hit("RUSH", "LOCK", 9, 4); Def("LOCK", "BOLT"); Add("BOLT", "PIERCE", new SingleAttackIntent(() => 24 + 4 * mark)); Hit("PIERCE", "EDGE", 42);
                Wait("ARMOR", "WHALE"); Hit("LAND", "WEAVE", 32); Hit("WEAVE", "CALL", 9, 4); Hit("CUT", "CALL", 40); Wait("CALL", "WHALE"); Hit("WHALE", "LAND", 80); Wait("BREAK", "LAND"); Hit("CHAIN", "NIGHT", 12, 3); Hit("NIGHT", "CALL", 46); break;
        }
        return new(list, list[0]);
    }
    sealed class FlowIntent : MultiAttackIntent
    {
        readonly int n, hits; readonly Func<int> more; internal FlowIntent(int baseHit, int repeat, Func<int> bonus) : base(baseHit, repeat) { n = baseHit; hits = repeat; more = bonus; }
        public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner) => new MultiAttackIntent(n + more(), hits).GetTotalDamage(targets, owner);
        public override MegaCrit.Sts2.Core.Localization.LocString GetIntentLabel(IEnumerable<Creature> targets, Creature owner) => new MultiAttackIntent(n + more(), hits).GetIntentLabel(targets, owner);
    }
    async Task Act(string id, IReadOnlyList<Creature> targets)
    {
        var c = new ThrowingPlayerChoiceContext();
        if (Changing) return; var before = Phase;
        var actor = Rig;
        var focus = targets.FirstOrDefault(x => !x.IsDead);
        async Task Cast(string move, Creature? target)
        {
            if (actor == null) return;
            var score = EnemyScore.Make(move);
            actor.Act(score, target);
            await actor.Wait(score.Strike);
        }
        if (id is "AIM" or "LOAD" or "MISS" or "LIFT" or "HIDE" or "EXPOSE" or "VEIL" or "LOCK" or "CALL" or "BREAK")
            await Cast(id, focus);
        Task Block(int n) => CreatureCmd.GainBlock(Creature, n, ValueProp.Move, null);
        async Task Power<T>(Creature t, int n) where T : PowerModel => await PowerCmd.Apply<T>(c, t, n, Creature, null);
        async Task Hit(int n, int count = 1)
        {
            var move = EnemyScore.Make(id, count);
            actor?.Act(move, focus);
            if (id == "WHALE") await GoldFx.Cue(Creature, focus, id, Phase);
            else if (actor != null) await actor.Wait(move.Strike);
            if (move.Heavy && actor != null && HeartLogic.MintEffects.enabled && MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance is { } room) HeartLogic.MintImpact(room);
            var old = targets.Sum(t => t.CurrentHp);
            try
            {
                for (int j = 0; j < count && !Creature.IsDead && before == Phase && !Changing; j++)
                {
                    if (j > 0 && actor != null) await actor.Beat(move, j);
                    if (Creature.IsDead || Changing || Phase != before) break;
                    await CreatureCmd.Damage(c, targets.Where(t => !t.IsDead).ToArray(), n, ValueProp.Move, Creature);
                }
            }
            finally { actor?.Release(move); }
            if (!Changing && role == 4 && before == 0 && Phase == 0 && id != "BURST" && !Creature.IsDead)
                mark = Math.Clamp(mark + (targets.Sum(t => t.CurrentHp) < old ? 1 : -1) + (id == "FLASH" ? 1 : 0), 0, Intel(1) ? 3 : 5);
        }
        switch (id)
        {
            case "AIM": aim = 0; break;
            case "SHOT": await Hit(31); break;
            case "LOAD": case "LIFT": await Block(id == "LOAD" ? 18 : 26); break;
            case "COVER":
            case "HEAL":
                var ally = Creature.CombatState!.HittableEnemies.Where(t => t != Creature).OrderByDescending(t => t.MaxHp - t.CurrentHp).FirstOrDefault();
                await Cast(id, ally ?? Creature);
                if (ally != null) { if (id == "HEAL") await CreatureCmd.Heal(ally, 30); else await CreatureCmd.GainBlock(ally, 24, ValueProp.Move, null); }
                else await Block(16); break;
            case "WATER": await Hit(18); break;
            case "DENT": await Hit(16); break;
            case "SWEEP": await Hit(19); break;
            case "HAMMER": await Hit(40); break;
            case "IGNITE": await Hit(22); blades = 3; break;
            case "HIDE": await Block(30); break;
            case "CLAIM": if (blades > 0) await Hit(12, 1 + blades); else await Power<VulnerablePower>(Creature, 1); blades = 0; break;
            case "EXPOSE": await Power<VulnerablePower>(Creature, 1); break;
            case "SLASH": await Hit(32); if (!Creature.IsDead) await Power<StrengthPower>(Creature, 2); break;
            case "TWIN": await Hit(10 + mark, 2); break;
            case "FLASH": await Hit(22 + mark); break;
            case "VEIL": await Block(38); await Power<StrengthPower>(Creature, 2); break;
            case "SURGE": await Hit(8 + mark, 4); break;
            case "BURST": await Hit(30 + 5 * mark); mark = 0; break;
            case "EDGE": await Hit(14, 2); break;
            case "RUSH": await Hit(9, 4); break;
            case "LOCK": await Block(45); mark = Math.Min(6, mark + 2); break;
            case "BOLT": await Hit(24 + 4 * mark); mark = cards = 0; break;
            case "PIERCE": await Hit(42); if (!Changing && Phase == before) foreach (var t in targets.Where(t => !t.IsDead)) await Power<WeakPower>(t, 2); break;
            case "LAND": await Hit(32); if (!Creature.IsDead) await Block(32); break;
            case "WEAVE": await Hit(9, 4); break;
            case "CUT": await Hit(40); break;
            case "CALL": await Summon(c); break;
            case "WHALE":
                charging = false;
                if (!certificate && (Intel(4) || Debt(4))) { certificate = true; await Cast("BREAK", focus); await Power<VulnerablePower>(Creature, 2); GoldChat.Say(Zhongli, "依约，此招作罢。"); }
                else { Refresh(); await Hit(80); }
                break;
            case "BREAK": await Power<VulnerablePower>(Creature, 2); break;
            case "CHAIN": await Hit(12, 3); break;
            case "NIGHT": await Hit(46); if (!Creature.IsDead) await Power<StrengthPower>(Creature, 2); break;
        }
        Refresh();
    }
}








