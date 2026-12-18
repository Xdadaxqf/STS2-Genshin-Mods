#if HU_TEST
using Godot;
namespace HutaoMod;
internal static class BalanceChecks{
 internal static async Task Check(Player p,CombatState state,Creature enemy,HatBase hat,PlayerChoiceContext ctx){
  var pc=p.PlayerCombatState!;var me=p.Creature;
  void Require(bool ok,string note){if(!ok)throw new Exception("balance "+note);}
  async Task Play<T>(bool plus=false) where T:PlumCard{
   var ca=state.CreateCard<T>(p);if(plus)ca.UpgradeInternal();
   var cost=ca.EnergyCost.GetAmountToSpend();
   var play=new CardPlay{Card=ca,Player=p,Target=ca.TargetType==TargetType.AnyEnemy?enemy:null,ResultPile=PileType.Discard,Resources=new(){EnergySpent=cost,EnergyValue=cost,StarsSpent=0,StarValue=0},IsAutoPlay=false,PlayIndex=0,PlayCount=1};
   await hat.BeforeCardPlayed(play);await ca.TryPlayTest(ctx,play);await hat.AfterCardPlayed(ctx,play);
  }
  async Task Reset(){
   await hat.BeforeCombatStart();me.LoseBlockInternal(me.Block);
   pc.Hand.Clear(true);pc.DiscardPile.Clear(true);pc.DrawPile.Clear(true);
   foreach(var badge in me.Powers.OfType<PlumStatus>().ToArray())await PowerCmd.Remove(badge);
   foreach(var badge in enemy.Powers.OfType<Sign1>().ToArray())await PowerCmd.Remove(badge);
   me.SetCurrentHpInternal(40);
  }
  await Reset();
  for(int j=0;j<5;j++)await Play<SecretSpear>();
  Require(hat.Flowers[enemy]==8,"cap");
  foreach(var n in new[]{8,4,2,1}){
   int startHp=enemy.CurrentHp;await hat.BeforeSideTurnEnd(ctx,me.Side,[me]);
   Require(startHp-enemy.CurrentHp==n*4&&hat.Flowers.GetValueOrDefault(enemy)==n/2,"decay "+n);
  }
  Require(!hat.AnyFlower&&!enemy.Powers.OfType<Sign1>().Any(),"clear");
  await Reset();
  Require(Life.Tier(41,81)==0&&Life.Tier(40,81)==1&&Life.Tier(21,81)==1&&Life.Tier(20,81)==2,"odd hp");
  me.SetCurrentHpInternal(43);
  Require(state.CreateCard<ButterflyStep>(p).GetDescriptionForPile(PileType.Hand).Contains("40 · 彼岸"),"preview");
  await CreatureCmd.Damage(ctx,me,3,ValueProp.Unpowered|ValueProp.Unblockable,enemy);
  Require(!hat.Paid&&me.CurrentHp==40&&me.Powers.OfType<FarShore>().Any(),"enemy damage");
  await CreatureCmd.Heal(me,1);
  Require(!me.Powers.OfType<FarShore>().Any(),"exit");
  me.SetCurrentHpInternal(22);int before=enemy.CurrentHp;
  await Play<HT008>();
  Require(hat.Paid&&me.CurrentHp==20&&before-enemy.CurrentHp==17&&me.Powers.OfType<LastEmber>().Any(),"ember hit");
  await CreatureCmd.Heal(me,2);before=enemy.CurrentHp;await Play<HT008>();
  Require(before-enemy.CurrentHp==13,"reentry");
  await hat.AfterPlayerTurnStart(ctx,p);hat.Dance=0;
  before=enemy.CurrentHp;await Play<HT010>();Require(before-enemy.CurrentHp==12&&!hat.Paid,"multi hit");
  me.SetCurrentHpInternal(2);
  Require(state.CreateCard<HT008>(p).GetDescriptionForPile(PileType.Hand).Contains("生命不足"),"warning");
  Require(Life.CanPay(24,me)==false&&Life.CanPay(8,me)==false,"blocked");
  var selector=new MegaCrit.Sts2.Core.TestSupport.TestCardSelector();
  using(var scope=CardSelectorStack.SetTestSelector(selector)){
   foreach(int start in new[]{18,20,38,40}){
    await Reset();me.SetCurrentHpInternal(start);await Play<SecretSpear>();
    selector.PrepareToSelect(new int[]{0});await Play<SpiritSoothe>();
    int end=start<=20?20:40;
    Require(me.CurrentHp==end&&hat.Heals==6-end+start,"hold "+start+" hp="+me.CurrentHp);
    await Play<SpiritSoothe>();Require(me.CurrentHp==start+6&&hat.Heals==0,"release");
   }
  }
  GD.Print("[HT] life thresholds, previews, enemy damage, reentry, controlled heals PASS");
  await Reset();me.SetCurrentHpInternal(80);
  await Play<ButterflyStep>();Require(hat.Veils==0&&hat.VeilPaid==3,"3/6");
  await CreatureCmd.Damage(ctx,me,6,ValueProp.Move,enemy);
  Require(hat.Veils==0&&hat.VeilPaid==3,"enemy cannot pay");
  await Play<ButterflyStep>();Require(hat.Veils==1&&hat.VeilPaid==0,"6/6");
  me.SetCurrentHpInternal(43);await Play<ButterflyStep>();await Play<ButterflyStep>();
  Require(hat.Veils==2&&hat.VeilPaid==0&&pc.Hand.Cards.OfType<ButterflyVeil>().Count()==1,"cap");
  var token=pc.Hand.Cards.OfType<ButterflyVeil>().Single();
  Require(token.Title=="蝶隐"&&token.GetDescriptionForPile(PileType.Hand).Contains("减半")&&token.Keywords.Contains(CardKeyword.Retain)&&token.Keywords.Contains(CardKeyword.Exhaust)&&token.EnergyCost.Canonical==1,"token");
  me.SetCurrentHpInternal(20);me.LoseBlockInternal(me.Block);
  await token.TestCast(ctx);await token.TestCast(ctx);
  Require(hat.Veils==1&&!hat.CanVeil&&me.Block==8,"once");
  await CreatureCmd.GainBlock(me,30,ValueProp.Unpowered,null);
  await hat.BeforeSideTurnEnd(ctx,me.Side,[me]);
  await CreatureCmd.Damage(ctx,me,100,ValueProp.Move,enemy);
  Require(me.CurrentHp==8&&me.Block==0,"100 hit "+me.CurrentHp);
  await Play<ButterflyStep>();Require(me.CurrentHp==5&&hat.VeilPaid==3,"payment unaffected");
  await hat.AfterPlayerTurnStart(ctx,p);
  Require(!me.Powers.OfType<VeilGuard>().Any()&&hat.CanVeil,"expiry");
  me.SetCurrentHpInternal(35);me.LoseBlockInternal(me.Block);await token.TestCast(ctx);
  Require(me.Block==0&&hat.Veils==0,"no bonus");
  await CreatureCmd.GainBlock(me,30,ValueProp.Unpowered,null);
  for(int i=0;i<4;i++)await CreatureCmd.Damage(ctx,me,24,ValueProp.Move,enemy);
  Require(me.CurrentHp==17,"4x24 "+me.CurrentHp);
  await Reset();for(int i=0;i<CardPile.MaxCardsInHand;i++)pc.Hand.AddInternal(state.CreateCard<PlumStrike>(p),-1,true);
  await hat.AfterPlayerTurnStart(ctx,p);
  Require(hat.Veils==1&&!pc.Hand.Cards.OfType<ButterflyVeil>().Any(),"full");
  pc.Hand.Clear(true);await Play<PlumGuard>();Require(pc.Hand.Cards.OfType<ButterflyVeil>().Count()==1,"retry");
  await hat.AfterCombatEnd(null!);Require(hat.Veils==0&&hat.VeilPaid==0,"cleanup");
  GD.Print("[HT] ButterflyVeil 100 vs 38 block = 12 HP loss, 4x24 vs 30 = 18, payment, cap, full hand, expiry PASS");
  foreach(bool plus in new[]{false,true}){
   await Reset();int hp=enemy.CurrentHp;
   Require(state.CreateCard<HT023>(p).EnergyCost.Canonical==1,"cost");
   await Play<HT023>(plus);await hat.AfterPlayerTurnStart(ctx,p);me.LoseBlockInternal(me.Block);
   await Play<HT025>(plus);
   Require(hp-enemy.CurrentHp==(plus?48:40)&&me.Block==(plus?18:13),"dance "+(hp-enemy.CurrentHp)+"/"+me.Block);
   var block=me.Block;await Play<PlumStrike>();Require(me.Block==block,"once");
   await Reset();await Play<HT043>(plus);await Play<HT028>();hp=enemy.CurrentHp;
   await Play<HT044>(plus);Require(hp-enemy.CurrentHp==(plus?58:32)&&hat.Flowers.GetValueOrDefault(enemy)==(plus?0:1),"burns");
   await Reset();await Play<HT057>(plus);await Play<HT065>(plus);await Play<HT064>();
   hp=enemy.CurrentHp;
   foreach(var card in pc.Hand.Cards.ToArray())await CardCmd.Exhaust(ctx,card,true,true);
   Require(me.Block==18&&hp-enemy.CurrentHp==(plus?28:18),"ghost "+me.Block+"/"+(hp-enemy.CurrentHp));
  }
  GD.Print("[HT] 3 combos normal and upgraded PASS");
  await Reset();await Play<SecretSpear>();me.SetCurrentHpInternal(80);await Play<SpiritSoothe>();
  Require(hat.Heals==6,"full health");
  me.SetCurrentHpInternal(79);await Play<SpiritSoothe>();Require(me.CurrentHp==80&&hat.Heals==5,"overheal");
  me.SetCurrentHpInternal(35);await Play<SpiritSoothe>();await Play<SpiritSoothe>();Require(me.CurrentHp==40&&hat.Heals==0,"limit");
  me.SetCurrentHpInternal(3);hat.Dance=0;await Play<ButterflyStep>();Require(me.CurrentHp==3&&hat.Dance==0,"life cost");
  await Reset();await PlayerCmd.SetEnergy(0,p);
  for(int i=0;i<9;i++)pc.DrawPile.AddInternal(state.CreateCard<PlumStrike>(p),-1,true);
  await Play<HT077>(true);Require(pc.Energy==1&&pc.Hand.Cards.Count==2,"energy");
  await Play<HT016>(true);Require(me.CurrentHp==38&&pc.Hand.Cards.Count==6&&pc.Hand.Cards.OfType<ButterflyVeil>().Count()==1,"draw");
  await PlayerCmd.LoseEnergy(1,p);await Play<HT083>();
  var free=pc.Hand.Cards.OfType<PlumStrike>().First();Require(free.CombatState==state,"hand scope");await Play<LittleGhost>();
  Require(free.EnergyCost.GetWithModifiers(CostModifiers.All)==0,"free token");
  await Play<PlumStrike>();Require(free.EnergyCost.GetWithModifiers(CostModifiers.All)==1,"cost resets");
  await Play<HT083>();await hat.BeforeSideTurnEnd(ctx,me.Side,[me]);Require(free.EnergyCost.GetWithModifiers(CostModifiers.All)==1,"discount expiry");
  await PlayerCmd.SetEnergy(3,p);await Reset();
  GD.Print("[HT] zero cost, healing and payment limits PASS");
 }
}
#endif




