using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;
namespace RaidenMod;
internal static class DreamChat
{
    // Same component as FlavorSynchronizer. Never replace a real multiplayer ping.
    internal static void Say(Creature? speaker, string text)
    {
        var room = NCombatRoom.Instance;
        if (speaker == null || room == null || !room.IsInsideTree() || room.GetCreatureNode(speaker) is not { } actor) return;
        var parent = room.CombatVfxContainer;
        var name = "DreamSpeech" + actor.GetInstanceId();
        var bubble = NSpeechBubbleVfx.Create(text, speaker, 3.1, speaker.Player?.Character.SpeechBubbleColor ?? VfxColor.White);
        if (bubble == null) return;
        if (parent.GetNodeOrNull<NSpeechBubbleVfx>(name) is { } old) { old.Name = "Fading" + old.GetInstanceId(); old.QueueFreeSafely(); }
        bubble.Name = name;
        parent.AddChildSafely(bubble);
    }
}
[RegisterMonster] public sealed class DreamShogun : ModMonsterTemplate
{
    const int hp=450;
    public override int MinInitialHp => hp;
    public override int MaxInitialHp => hp;
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Where(x => x != VisualsPath); public override bool HasDeathSfx => false;
    public override bool ShouldShowInCompendium => false;
    protected override NCreatureVisuals? TryCreateCreatureVisuals() => DreamRig.Create();
    protected override ModAnimStateMachine? SetupCustomCombatAnimationStateMachine(Node root, MonsterModel m) => DreamRig.Bind(root);
    internal int Phase; internal bool Changing; int scaleHp, threshold;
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
        n.GetNode<Control>("%HealthBar").Visible = !locked;
    }
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? card, DamagePreviewTiming timing)
     => target == Creature && Changing ? 0 : amount;
    DreamRig? Rig => DreamRig.Find(NCombatRoom.Instance?.GetCreatureNode(Creature)?.Visuals);
    public override bool ShouldDie(Creature creature) => creature != Creature || Phase==2;
    void Next(string move) => SetMoveImmediate((MoveState)MoveStateMachine!.States[move],true);
    public override async Task AfterPreventingDeath(Creature creature){
        if(creature!=Creature || Phase==2)return;
        var was=Changing;Changing=true;
        await CreatureCmd.SetCurrentHp(Creature,1);
        if(was)return;
        threshold=0;
        foreach(var p in Creature.Powers.ToArray())
            if(p.Type==MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff || p is StrengthPower)await PowerCmd.Remove(p);
        Next(Phase==0?"RISE":"AWAKE");
        LockView(true);
        DreamChat.Say(Creature,Phase==0?"你已经发生了变化。":"此身，即是永恒。");
    }
    public override async Task BeforeSideTurnStart(PlayerChoiceContext c,CombatSide side,IReadOnlyList<Creature> participants,ICombatState state){
        if(side!=CombatSide.Player || Creature.IsDead)return;
        if(scaleHp==0)scaleHp=Creature.MaxHp;
        if(Changing){
            Phase++;
            await CreatureCmd.SetMaxAndCurrentHp(Creature,(int)Math.Round((Phase==1?850:600)*scaleHp/450d));
            Changing=false;LockView(false);Rig?.SetPhase(Phase);
            // RollMove advances RISE / AWAKE to the opening attack.
        }
    }
    public override Task AfterDamageReceived(PlayerChoiceContext c,Creature target,DamageResult result,ValueProp props,Creature? dealer,CardModel? card){
        if(target==Creature&&!Changing&&threshold>0&&!target.IsDead && (threshold-=result.UnblockedDamage)<=0){
            Next(Phase==1?"BREAK":"STOP");
            if(Phase==2)Rig?.Disrupt();
            DreamChat.Say(Creature,"你的意志，我已知晓。");
        }
        return Task.CompletedTask;
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine(){
        var list=new List<MoveState>();
        void Add(string id,string next,int n=0,int count=1){
            AbstractIntent intent=n==0?(id=="WARD"?new DefendIntent():new BuffIntent()):count==1?new SingleAttackIntent(n):new MultiAttackIntent(n,count);
            list.Add(new(id,targets=>Act(id,targets,n,count),intent){FollowUpStateId=next});
        }
        Add("CUT","WARD",10,3);Add("WARD","BOLT");Add("BOLT","CUT",38);
        Add("RISE","STORM");Add("STORM","HAND",9,4);Add("HAND","CALL",42);
        Add("CALL","END");Add("END","STORM",90);Add("BREAK","STORM");
        Add("AWAKE","A");Add("A","B",10,3);Add("B","C",38);Add("C","D",12,4);
        Add("D","E",52);Add("E","F");Add("F","A",120);Add("STOP","A");
        return new(list,list[0]);
    }
    async Task Act(string id,IReadOnlyList<Creature> targets,int n,int count){
        if(Changing)return;
        var c=new ThrowingPlayerChoiceContext();
        threshold=0;
        if(id=="WARD"){
            await CreatureCmd.GainBlock(Creature,45,ValueProp.Move,null);
            await PowerCmd.Apply<StrengthPower>(c,Creature,3,Creature,null);
        }
        if(id is "CALL" or "E"){
            threshold=(id=="CALL"?90:120)+70*Math.Max(0,targets.Count(t=>!t.IsDead)-1);
            if(id=="E")Rig?.Gather();
            DreamChat.Say(Creature,$"下回合对我造成 {threshold} 点生命伤害，可打断此刀。");
        }
        if(id is "BREAK" or "STOP")await PowerCmd.Apply<VulnerablePower>(c,Creature,1,Creature,null);
        for(int j=0;j<count && n>0 && !Changing && !Creature.IsDead;j++){
            async Task Hit(){
                if(!Changing&&!Creature.IsDead)
                    await CreatureCmd.Damage(c,targets.Where(t=>!t.IsDead).ToArray(),n,ValueProp.Move,Creature);
            }
            var rig=Rig;
            if(Phase==2 && rig!=null){
                var target=targets.Where(t=>!t.IsDead)
                    .OrderByDescending(t=>t.Player!=null&&MegaCrit.Sts2.Core.Context.LocalContext.IsMe(t.Player))
                    .Select(t=>NCombatRoom.Instance?.GetCreatureNode(t)).FirstOrDefault(node=>node!=null);
                if(target!=null){await rig.Fly(id,j,target.VfxSpawnPosition,Hit);continue;}
                rig.ResetStorm();
            }
            if(rig!=null){rig.Play("Attack",false);await Task.Delay(120);}
            await Hit();
        }
    }
}





