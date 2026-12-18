#if HU_TEST
using Godot;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
namespace HutaoMod;
internal static class DoubleCheck{
 internal static async Task Run(){
  var asm=AppDomain.CurrentDomain.GetAssemblies().Single(m=>m.GetType("Wtw.Gojo.KeQiuCombat")!=null);
  var type=asm.GetType("Wtw.Gojo.KeQiuCombat")!;
  foreach(int n in new[]{1,2,4}){
   var team=Enumerable.Range(1,n).Select(i=>Player.CreateForNewRun(ModelDb.Character<Walnut>(),UnlockState.all,(ulong)i)).ToArray();
   foreach(var p in team)p.InitializeSeed("DOUBLE");
   var run=RunState.CreateForTest(team,seed:"DOUBLE");
   var data=asm.GetType("Wtw.Gojo.KeQiuQiangZheRunData")!;
   var option=Activator.CreateInstance(asm.GetType("Wtw.Gojo.KeQiuQiangZheRestSiteOption")!,team[0])!;
   for(int i=0;i<2;i++)await (Task)option.GetType().GetMethod("OnSelect")!.Invoke(option,null)!;
   int count=(int)data.GetMethod("GetCountForExternal")!.Invoke(null,[run])!;
   GD.Print("[HT] camp count="+count+" models="+string.Join(",",run.RunModels.Select(x=>x.GetType().Name)));
   Require(count==2,"camp count");
   var state=new CombatState(runState:run);
   foreach(var p in team){p.ResetCombatState();state.AddPlayer(p);}
   var field=HarmonyLib.AccessTools.Field(typeof(CombatManager),"_turnState");
   var turn=Activator.CreateInstance(field.FieldType,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic,null,[state],null)!;
   HarmonyLib.AccessTools.Property(field.FieldType,"IsInProgress").SetValue(turn,true);field.SetValue(CombatManager.Instance,turn);
   var ctx=new ThrowingPlayerChoiceContext();
   foreach(int hp in new[]{55,165,360}){
    var foe=state.CreateCreature(ModelDb.Monster<MegaCrit.Sts2.Core.Models.Monsters.BigDummy>().ToMutable(),CombatSide.Enemy,null);
    state.AddCreature(foe);foe.Monster!.SetUpForCombat();foe.Monster.RollMove(team.Select(p=>p.Creature).ToList());foe.SetMaxHpInternal(hp);foe.SetCurrentHpInternal(hp);
    if(!foe.Powers.Any(m=>m.GetType().Name=="KeQiuBuffDoublePower"))await (Task)type.GetMethod("ApplyToCreatureAsync")!.Invoke(null,[state,foe,count])!;
    GD.Print($"[HT] double n={n} {hp} -> {foe.CurrentHp}/{foe.MaxHp} "+string.Join(" ",foe.Powers.Select(x=>x.GetType().Name+"="+x.Amount)));
    var h=HatBase.Find(team[0])!;await h.BeforeCombatStart();
    var card=state.CreateCard<SecretSpear>(team[0]);await card.TryPlayTest(ctx,new CardPlay{Card=card,Player=team[0],Target=foe,ResultPile=PileType.Discard,Resources=default,IsAutoPlay=false,PlayIndex=0,PlayCount=1});
    Require(h.Flowers[foe]==2&&foe.Powers.OfType<Sign1>().Single().Amount==2,"flower");
    await PowerCmd.Apply<StrengthPower>(ctx,foe,2,foe,null);
    GD.Print("[HT] after +2 str="+foe.Powers.OfType<StrengthPower>().Single().Amount);
    if(hp==360){
     var self=team[0].Creature;self.SetCurrentHpInternal(20);await h.AfterPlayerTurnStart(ctx,team[0]);
     self.LoseBlockInternal(self.Block);
     var token=team[0].PlayerCombatState!.Hand.Cards.OfType<ButterflyVeil>().Single();
     await token.TestCast(ctx);
     await CreatureCmd.GainBlock(self,30,ValueProp.Unpowered,null);
     int str=foe.Powers.OfType<StrengthPower>().Single().Amount;
     await CreatureCmd.Damage(ctx,self,100-str,ValueProp.Move,foe);
     Require(self.CurrentHp==8,"double veil "+self.CurrentHp);
     GD.Print("[HT] double veil n="+n+" hp="+self.CurrentHp+" PASS");
    }
   }
  }
  GD.Print("[HT] DOUBLE PASS");
 }
 static void Require(bool ok,string name){if(!ok)throw new Exception(name);}
}
#endif


