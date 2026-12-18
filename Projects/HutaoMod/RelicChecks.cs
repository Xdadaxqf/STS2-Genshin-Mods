#if HU_TEST
using Godot;
namespace HutaoMod;
internal static class RelicChecks{
 internal static async Task Run(Player p,CombatState state,Creature enemy,HatBase hat,PlayerChoiceContext ctx){
  var pc=p.PlayerCombatState!;var me=p.Creature;
  void Assert(bool ok,string name){if(!ok)throw new Exception("relic "+name);}
  async Task Play<T>(int cost=1) where T:PlumCard{
   var ca=state.CreateCard<T>(p);
   var play=new CardPlay{Card=ca,Player=p,Target=ca.TargetType==TargetType.AnyEnemy?enemy:null,ResultPile=PileType.Discard,Resources=new(){EnergySpent=cost,EnergyValue=cost,StarsSpent=0,StarValue=0},IsAutoPlay=false,PlayIndex=0,PlayCount=1};
   await hat.BeforeCardPlayed(play);await ca.TryPlayTest(ctx,play);await hat.AfterCardPlayed(ctx,play);
  }
  var all=p.Character.RelicPool.AllRelics.OfType<Keepsake>().ToArray();
  Assert(all.Length==9,"count "+all.Length);
  foreach(var item in all)p.AddRelicInternal(item.ToMutable(),-1,true);
  int max=me.MaxHp;
  await p.GetRelic<HomaStaff>()!.AfterObtained();Assert(me.MaxHp==max+6,"hp");
  me.SetCurrentHpInternal(46);enemy.SetMaxHpInternal(10000);enemy.SetCurrentHpInternal(10000);
  for(int i=0;i<8;i++)pc.DrawPile.AddInternal(state.CreateCard<PlumStrike>(p),-1,true);
  hat.TakeLetter();
  await hat.BeforeCombatStart();await hat.AfterPlayerTurnStart(ctx,p);
  Assert(pc.Hand.Cards.OfType<LittleGhost>().Count()==2&&hat.Flowers[enemy]==2,"paper/vase");
  await Play<ButterflyStep>(0);Assert(pc.Hand.Cards.Count==4&&pc.Hand.Cards.OfType<ButterflyVeil>().Count()==1,"beads");
  int start=enemy.CurrentHp;
  await Play<HT010>();Assert(start-enemy.CurrentHp==18,"staff multi "+(start-enemy.CurrentHp));
  await Play<HT010>();Assert(start-enemy.CurrentHp==30,"staff once");
  int block=me.Block;
  await Play<PlumGuard>();Assert(me.Block-block==9,"seal "+(me.Block-block));
  int gold=p.Gold;
  await Play<LittleGhost>(0);await Play<LittleGhost>(0);Assert(p.Gold==gold+3,"purse");
  int count=pc.Hand.Cards.Count;
  await CreatureCmd.Heal(me,5);
  Assert(pc.Hand.Cards.Count==count+1,"key "+pc.Hand.Cards.Count+" "+count);
  hat.Dance=3;hat.Flowers[enemy]=1;block=me.Block;
  await hat.BeforeSideTurnEnd(ctx,me.Side,[me]);Assert(me.Block==block+5,"bell");
  await hat.AfterPlayerTurnStart(ctx,p);Assert(hat.Dance==1,"pin");
  await hat.AfterCombatEnd(null!);await hat.AfterCombatVictory(null!);
  Assert(p.Gold==gold+43&&hat.Deliveries==1,"delivery");
  await hat.BeforeCombatStart();await hat.AfterPlayerTurnStart(ctx,p);
  await CreatureCmd.Damage(ctx,me,1,ValueProp.Unpowered|ValueProp.Unblockable,enemy);
  await hat.AfterCardExhausted(ctx,state.CreateCard<LittleGhost>(p),true);
  await Play<LittleGhost>(0);
  pc.Hand.Clear(true);
  await hat.AfterPlayerTurnStart(ctx,p);
  Assert(pc.Hand.Cards.Count==1&&p.Gold==gold+43,"deferred purse");
  await hat.AfterCombatEnd(null!);await hat.AfterCombatVictory(null!);
  Assert(p.Gold==gold+58&&hat.Deliveries==0,"broken "+p.Gold);
  foreach(var item in p.Relics.OfType<Keepsake>().ToArray())p.RemoveRelicInternal(item,true);
  pc.Hand.Clear(true);pc.DrawPile.Clear(true);
  me.SetMaxHpInternal(max);me.SetCurrentHpInternal(40);
  me.LoseBlockInternal(me.Block);
  await hat.BeforeCombatStart();await hat.AfterPlayerTurnStart(ctx,p);
  GD.Print("[HT] 9 relics and 2 deliveries PASS");
 }
}
#endif
