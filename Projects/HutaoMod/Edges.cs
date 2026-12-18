#if HU_TEST
using Godot;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Runs;
namespace HutaoMod;
internal static class Edges{
 internal static async Task Check(Player p,CombatState state,Creature enemy,HatBase hat,PlayerChoiceContext ctx){
  var pc=p.PlayerCombatState!;var me=p.Creature;
  enemy.SetMaxHpInternal(50000);enemy.SetCurrentHpInternal(50000);
  var selector=new TestCardSelector();
  HarmonyLib.AccessTools.Property(typeof(RunManager),"CardSelectorStack").SetValue(RunManager.Instance,new CardSelectorStack(p.RunState));
  using var scope=CardSelectorStack.SetTestSelector(selector);
  async Task Play<T>() where T:PlumCard{
   var ca=state.CreateCard<T>(p);
   var play=new CardPlay{Card=ca,Player=p,Target=ca.TargetType==TargetType.AnyEnemy?enemy:null,ResultPile=PileType.Discard,Resources=default,IsAutoPlay=false,PlayIndex=0,PlayCount=1};
   await hat.BeforeCardPlayed(play);await ca.TryPlayTest(ctx,play);await hat.AfterCardPlayed(ctx,play);
  }
  void Assert(bool ok,string test){if(!ok)throw new Exception("case "+test);}
  PlumFx.Cues.Clear();me.SetCurrentHpInternal(43);hat.Dance=0;
  await Play<ButterflyStep>();Assert(hat.Dance==2&&me.CurrentHp==40,"pay");
  int hp=enemy.CurrentHp;
  await Play<HT010>();Assert(hp-enemy.CurrentHp==12&&hat.Dance==1,"multi");
  await Play<HT025>();Assert(hp-enemy.CurrentHp==52&&hat.Dance==0&&hat.Flowers[enemy]==4,"ultimate");
  var farewell=state.CreateCard<HT040>(p);Assert(farewell.IsValidTarget(enemy),"target marked");
  await PowerCmd.Remove(enemy.Powers.OfType<Sign1>().First());Assert(!farewell.IsValidTarget(enemy)&&!hat.AnyFlower,"cleanse");
  await Play<SecretSpear>();await Play<SpiritSoothe>();Assert(me.CurrentHp==46,"heal");
  await Play<SpiritSoothe>();Assert(me.CurrentHp==46,"heal cap");
  hp=enemy.CurrentHp;await hat.BeforeSideTurnEnd(ctx,me.Side,[me]);Assert(hp-enemy.CurrentHp==6&&hat.Flowers[enemy]==1,"burn");
  await Play<HT039>();await Play<HT046>();hp=enemy.CurrentHp;await Play<HT037>();await Play<HT037>();
  Assert(hp-enemy.CurrentHp==35&&hat.Flowers[enemy]==1,"rebloom");
  await Play<HT044>();Assert(!hat.AnyFlower,"chain decay");
  foreach(var (kind,expected) in new (string,int)[]{("dance",1),("cleave",1),("spirit",2),("heal",1),("fall",2),("burn",5),("mark",3)})
   Assert(PlumFx.Cues.Count(x=>x==kind)==expected,"cue "+kind+" "+string.Join(",",PlumFx.Cues));
  GD.Print("[HT] cue sequence PASS");
  pc.Hand.Clear(true);pc.DiscardPile.Clear(true);
  for(int j=0;j<CardPile.MaxCardsInHand;j++)pc.Hand.AddInternal(state.CreateCard<PlumStrike>(p),-1,true);
  await Play<HT064>();Assert(pc.Hand.Cards.Count==CardPile.MaxCardsInHand&&pc.DiscardPile.Cards.OfType<LittleGhost>().Count(x=>x.IsUpgraded)==3,"overflow");
  pc.Hand.Clear(true);await Play<HT049>();
  me.LoseBlockInternal(me.Block);
  await CardCmd.Exhaust(ctx,pc.Hand.Cards.First(),false,true);Assert(me.Block==0,"active exhaust");
  await CardCmd.Exhaust(ctx,pc.Hand.Cards.First(),true,true);Assert(me.Block==4,"ethereal");
  pc.Hand.AddInternal(state.CreateCard<PlumStrike>(p),-1,true);
  await Play<HT052>();Assert(pc.Hand.Cards.Count==1&&me.Block==10,"skip");
  for(int j=0;j<4;j++)pc.DrawPile.AddInternal(state.CreateCard<PlumStrike>(p),-1,true);
  await Play<HT083>();var next=pc.Hand.Cards.OfType<PlumStrike>().First();
  GD.Print($"[HT] cost {next.EnergyCost.GetAmountToSpend()} combat={next.CombatState!=null} direct={hat.TryModifyEnergyCostInCombat(next,1,out var mod)} {mod}");
  Assert(next.EnergyCost.GetWithModifiers(CostModifiers.All)==0,"discount");
  await Play<LittleGhost>();Assert(next.EnergyCost.GetWithModifiers(CostModifiers.All)==0,"free");
  await Play<PlumStrike>();Assert(next.EnergyCost.GetWithModifiers(CostModifiers.All)==1,"consumed");
  GD.Print("[HT] EDGES PASS");
  await hat.BeforeCombatStart();
  foreach(var badge in me.Powers.OfType<PlumStatus>().ToArray())await PowerCmd.Remove(badge);
  Assert(!enemy.Powers.OfType<Sign1>().Any(),"cleared after chain");
 }
}
#endif



