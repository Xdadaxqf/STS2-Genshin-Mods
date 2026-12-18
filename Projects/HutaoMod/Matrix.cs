#if HU_TEST
using Godot;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Runs;
namespace HutaoMod;
internal static class Matrix {
 internal static async Task Scan(Player p,CombatState state,Creature enemy,HatBase hat,PlayerChoiceContext ctx){
  var all=typeof(PlumCard).Assembly.GetTypes().Where(t=>t.IsSubclassOf(typeof(PlumCard))&&!t.IsAbstract)
   .Select(t=>(PlumCard)typeof(ModelDb).GetMethods().Single(m=>m.Name=="Card"&&m.IsGenericMethodDefinition&&m.GetParameters().Length==0).MakeGenericMethod(t).Invoke(null,null)!).OrderBy(x=>x.No).ToArray();
  GD.Print("[HT] cards="+all.Length+" pool="+p.Character.CardPool.AllCards.Count());
  if(all.Length!=87||all.Select(x=>x.No).Distinct().Count()!=87)throw new Exception("catalog");
  foreach(var card in all){
   var m=card.ToMutable();if((card.EnergyCost.Canonical==0||card.No==78)&&card.No is not (3 or 74)&&!m.Keywords.Contains(CardKeyword.Exhaust))throw new Exception("zero card reusable "+card.No);_ = m.HoverTips.ToArray();var a=m.GetDescriptionForPile(PileType.None);m.UpgradeInternal();var b=m.GetDescriptionForPile(PileType.None);
   if(a.Contains("HUTAO_MOD")||b.Contains("HUTAO_MOD")||a.Contains("IfUpgraded")||b.Contains("IfUpgraded")||m.Title.Contains("HUTAO_MOD")||a==b&&card.No!=78||ResourceLoader.Load<Texture2D>(card.CustomPortraitPath)==null)throw new Exception("description "+card.No+" "+a+" "+b);
  }
  GD.Print("[HT] ALL descriptions PASS");
  var pc=p.PlayerCombatState!;var me=p.Creature;
  var selector=new TestCardSelector();
  HarmonyLib.AccessTools.Property(typeof(RunManager),"CardSelectorStack").SetValue(RunManager.Instance,new CardSelectorStack(p.RunState));
  using var scope=CardSelectorStack.SetTestSelector(selector);
  enemy.SetMaxHpInternal(50000);enemy.SetCurrentHpInternal(50000);
  int done=0;
  foreach(bool upgrade in new[]{false,true})foreach(var source in all.OrderBy(x=>x.No==85?1:0)){
   int n=source.No;GD.Print("[HT] run "+n+" "+upgrade);
   pc.Hand.Clear(true);pc.DrawPile.Clear(true);pc.DiscardPile.Clear(true);
   pc.Hand.AddInternal(state.CreateCard<LittleGhost>(p),-1,true);pc.Hand.AddInternal(state.CreateCard<PlumGuard>(p),-1,true);
   for(int j=0;j<6;j++)pc.DrawPile.AddInternal(state.CreateCard<PlumStrike>(p),-1,true);
   for(int j=0;j<2;j++)pc.DiscardPile.AddInternal(state.CreateCard<PlumStrike>(p),-1,true);
   me.SetCurrentHpInternal(n==24?48:upgrade?40:68);
   me.LoseBlockInternal(me.Block);
   var ca=(PlumCard)state.CreateCard(source,p);if(upgrade)ca.UpgradeInternal();
   var play=new CardPlay{Card=ca,Player=p,Target=ca.TargetType==TargetType.AnyEnemy?enemy:null,ResultPile=PileType.Discard,Resources=new(){EnergySpent=source.EnergyCost.Canonical,EnergyValue=source.EnergyCost.Canonical,StarsSpent=0,StarValue=0},IsAutoPlay=false,PlayIndex=0,PlayCount=1};
   if(n is 21 or 52 or 53 or 58 or 60 or 62 or 70 or 71 or 73 or 74 or 75 or 78)selector.PrepareToSelect(new int[]{0});
   if(n==40&&!hat.AnyFlower)throw new Exception("no mark");
   await hat.BeforeCardPlayed(play);await ca.TryPlayTest(ctx,play);await hat.AfterCardPlayed(ctx,play);
   if(n==6){var ghost=pc.Hand.Cards[0];await CardCmd.Exhaust(ctx,ghost,true,true);if(me.Block<4)throw new Exception("ghost");}
   if(n==49&&pc.Hand.Cards.OfType<LittleGhost>().Count(x=>x.IsUpgraded)!=(upgrade?2:1))throw new Exception("ghost count");
   if(n==74&&(pc.Hand.Cards.Count!=(upgrade?4:3)||ca.Keywords.Contains(CardKeyword.Exhaust)))throw new Exception("discard");
   if(n==75&&!pc.Hand.Cards.First().ShouldRetainThisTurn)throw new Exception("retain");
   if(n==78&&ca.EnergyCost.GetWithModifiers(CostModifiers.None)!=(upgrade?0:1))throw new Exception("cost");
   if(n==87){await hat.BeforeSideTurnEnd(ctx,me.Side,[me]);await hat.AfterPlayerTurnStart(ctx,p);}
   done++;
  }
  GD.Print("[HT] ALL plays "+done+" PASS");
 }
}
#endif


