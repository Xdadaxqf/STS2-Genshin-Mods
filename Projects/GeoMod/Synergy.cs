using Godot;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.Models.Monsters;
namespace GeoMod;

// Isolated in-memory fixtures, entered only by GEO_SMOKE.
internal sealed class Synergy {
 readonly Player p=Player.CreateForNewRun(ModelDb.Character<Warden>(),UnlockState.all,1);
 readonly ThrowingPlayerChoiceContext ctx=new();
 readonly CombatState state;
 readonly Creature enemy;
 Heart h=>p.GetRelic<Heart>()!;
 int Damage=>100000-enemy.CurrentHp;
 Synergy(){
  p.InitializeSeed("GEOSYNERGY");
  var run=RunState.CreateForTest([p]);
  state=new CombatState(runState:run);
  p.ResetCombatState();state.AddPlayer(p);

  enemy=state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(),CombatSide.Enemy,null);
  state.AddCreature(enemy);enemy.Monster!.SetUpForCombat();enemy.Monster.RollMove([p.Creature]);
  enemy.SetMaxHpInternal(100000);enemy.SetCurrentHpInternal(100000);
 }
 void Relic<T>() where T:SealBase=>p.AddRelicInternal(ModelDb.Relic<T>().ToMutable(),silent:true);
 async Task Drink<T>() where T:Vial{
  var v=(Vial)ModelDb.Potion<T>().ToMutable();
  p.AddPotionInternal(v,silent:true);
  await v.TestUse(ctx,v.TargetType==TargetType.AnyEnemy?enemy:p.Creature);
  p.RemoveUsedPotionInternal(v);
 }
 async Task Play<T>(bool upgrade=false) where T:GeoCard{
  await Play((GeoCard)state.CreateCard<T>(p),upgrade);
 }
 async Task Play(GeoCard m,bool upgrade){
  if(upgrade)m.UpgradeInternal();
  var play=new CardPlay{Card=m,Player=p,Target=m.TargetType==TargetType.AnyEnemy?enemy:null,ResultPile=PileType.Discard,Resources=default!,IsAutoPlay=false,PlayIndex=0,PlayCount=1};
  await m.TestPlay(ctx,play);
  await h.AfterCardPlayed(ctx,play);
 }
 Task End()=>h.BeforeSideTurnEnd(ctx,CombatSide.Player,[p.Creature]);
 static void Eq(string what,decimal actual,decimal expected){
  GD.Print($"[Combo] {(actual==expected?"PASS":"FAIL")} {what} actual={actual} expected={expected}");
 }
 async Task Case(string name){
  switch(name){
   case "pillar":
    Relic<Rock>();Relic<Seal>();Relic<Engine>();await h.BeforeCombatStart();
    await Drink<SpireVial>();await Play<Pillar03>();await Play<Pillar14>();
    int start=Damage;await Drink<Chime>();
    Eq("four pillars + growth + chime",Damage-start,126);Eq("resonance energy",h.DisplayAmount,12);
    break;
   case "jade":
    Relic<Clay>();Relic<Lock>();await h.BeforeCombatStart();
    await Play<Jade15>();await Drink<JadeVial>();Eq("shield bonus",h.ShieldValue,59);
    await Play<Jade08>();Eq("double",h.ShieldValue,118);
    await Play<Jade06>(true);Eq("shatter",Damage,354);Eq("shield spent",h.ShieldValue,0);break;
   case "star":
    Relic<Amber>();Relic<Sun>();await h.BeforeCombatStart();
    await Play<Star10>(true);await Drink<Essence>();Eq("star energy",h.DisplayAmount,13);
    await Play<Meteor>();Eq("sun meteor",Damage,135);Eq("meteor refund",h.DisplayAmount,10);
    await Play<Star04>();Eq("stun bonus",Damage,225);break;
   case "spear":
    Relic<Rope>();await h.BeforeCombatStart();await Drink<Valor>();
    await Play<Spear12>();await Play<Spear01>(true);Eq("spear echo",Damage,126);
    await End();Eq("stance decay",h.StanceForTest,6);break;
   case "pact":
    Relic<Scroll>();await h.BeforeCombatStart();
    await Play<Pact06>();await Drink<Amnesty>();await End();Eq("amnesty",p.Creature.CurrentHp,120);
    await Play<Pact06>();await End();Eq("scroll",p.Creature.CurrentHp,120);break;
   case "contract":
    await h.BeforeCombatStart();await Play<Pact06>();await Play<GeoStrike>();await Play<GeoStrike>();
    Eq("completed",h.DoneForTest,1);int old=Damage;await Play<Pact05>();
    Eq("punishment",Damage-old,32);break;
   case "link":
    Relic<Throne>();await h.BeforeCombatStart();await Play<Link10>();await Drink<Sovereign>();
    await Play<Link05>();Eq("royal shield",h.ShieldValue,75);await Play<Pillar06>();
    Eq("royal pulses",Damage,120);await Play<GeoStrike>();Eq("boosted strike",Damage,136);break;
   case "stone":
    await h.BeforeCombatStart();await Drink<Fossil>();await Play<Star04>();Eq("potion petrify",Damage,90);break;
   case "loop":
    Relic<Sun>();await h.BeforeCombatStart();await Play<Star10>(true);await Play<Link10>();await Play<Star11>();
    int prev=h.DisplayAmount;await Play<Meteor>();Eq("minimum net cost",prev-h.DisplayAmount,1);break;
   case "full":
    await h.BeforeCombatStart();
    var hand=p.PlayerCombatState!.Hand;
    for(int i=0;i<10;i++)hand.AddInternal(state.CreateCard<GeoGuard>(p),silent:true);
    await h.AfterPlayerTurnStart(ctx,p);
    hand.RemoveInternal(hand.Cards[0],silent:true);await Play<GeoStrike>();
    Eq("delayed core",hand.Cards.OfType<Core>().Count(),1);
    hand.RemoveInternal(hand.Cards[0],silent:true);await Play<GeoStrike>();
    Eq("no duplicate core",hand.Cards.OfType<Core>().Count(),1);break;
   case "cash":
    await h.BeforeCombatStart();await Play<Pact03>(true);Eq("gold",p.Gold,200);
    await Play<Pact08>();await Play<GeoStrike>();Eq("wealth",Damage,12);
    await Play<Pact10>();Eq("convert gold",p.Gold,0);Eq("convert shield",h.ShieldValue,215);break;
   case "debt":
    await h.BeforeCombatStart();await Play<Pact06>();await End();
    Eq("breach",p.Creature.CurrentHp,112);Eq("bypass jade",h.ShieldValue,33);break;
   case "reward":
    Relic<Invoice>();await h.BeforeCombatStart();
    var encounter=ModelDb.Encounter<MegaCrit.Sts2.Core.Models.Encounters.CeremonialBeastBoss>().ToMutable();
    var room=new MegaCrit.Sts2.Core.Rooms.CombatRoom(encounter,p.RunState);
    await h.AfterCombatVictory(room);Eq("invoice",p.Gold,162);Eq("boss relic",p.GetRelic<Throne>()!=null?1:0,1);break;
   case "draw":
    Relic<Nib>();await h.BeforeCombatStart();
    for(int j=0;j<6;j++)p.PlayerCombatState!.DrawPile.AddInternal(state.CreateCard<GeoGuard>(p),silent:true);
    await Play<Pact09>();await Play<Pact06>();await Play<GeoStrike>();
    Eq("patron draw",p.PlayerCombatState!.Hand.Cards.Count,3);Eq("patron energy",p.PlayerCombatState.Energy,1);break;
   case "chain":
    await h.BeforeCombatStart();await Play<Spear15>(true);
    Eq("chain self",h.StanceForTest,2);
    await Play<Spear01>();Eq("chain next hits",Damage,21);Eq("chain once per card",h.StanceForTest,4);
    await Play<GeoStrike>();Eq("no chain on strike",h.StanceForTest,4);break;
   case "late":
    await h.BeforeCombatStart();await Play<Jade13>();await Play<Jade11>();await Play<Star13>();await Play<Spear10>();await Play<Link13>();
    await End();Eq("jade compound",h.ShieldValue,18);
    await h.AfterPlayerTurnStart(ctx,p);Eq("jade renewal",h.ShieldValue,22);Eq("income",h.DisplayAmount,7);
    Eq("poise",h.StanceForTest,3);Eq("gift",p.PlayerCombatState!.Energy,1);break;
   case "reflect":
    await h.BeforeCombatStart();await Play<Jade12>();await CreatureCmd.Damage(ctx,p.Creature,10,ValueProp.Move,enemy);
    Eq("absorbed",h.ShieldValue,5);Eq("retaliation",Damage,3);Eq("no life loss",p.Creature.CurrentHp,120);break;
   case "start":
    Relic<Wine>();Relic<Lily>();Relic<Lance>();Relic<Helm>();Relic<Moon>();Relic<Throne>();await h.BeforeCombatStart();
    Eq("hand",h.ModifyHandDraw(p,5),10);await h.AfterPlayerTurnStart(ctx,p);
    Eq("core",p.PlayerCombatState!.Hand.Cards.OfType<Core>().Count(),1);
    Eq("start shield",h.ShieldValue,19);Eq("start stance",h.StanceForTest,3);Eq("start charge",h.DisplayAmount,5);
    Eq("start block",p.Creature.Block,8);break;
  }
 }
 async Task Sweep(CardModel model,bool plus){
  await h.BeforeCombatStart();
  var pcs=p.PlayerCombatState!;
  for(int i=0;i<6;i++)pcs.DrawPile.AddInternal(state.CreateCard<GeoGuard>(p),silent:true);
  var card=(GeoCard)state.CreateCard(model,p);
  await Play(card,plus);
  GD.Print($"[Sweep] {model.GetType().Name} {(plus?1:0)} {card.EnergyCost.GetAmountToSpend()} {Damage} {p.Creature.Block} {h.ShieldValue} {h.DisplayAmount} {pcs.Hand.Cards.Count} {pcs.Energy} {p.Gold} {h.StanceForTest} {h.DoneForTest}");
 }
 internal static async Task Run(){
  var cases="pillar jade star spear pact contract link stone loop full cash debt start draw reward chain late reflect".Split().Select(x=>(name:x,model:(CardModel?)null,plus:false)).ToList();
  if(System.Environment.GetEnvironmentVariable("GEO_QUICK")!="1")
  foreach(var model in ModelDb.Character<Warden>().CardPool.AllCards.Where(c=>c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare))
   foreach(bool plus in new[]{false,true})cases.Add((model.GetType().Name,model,plus));
  foreach(var (name,model,plus) in cases){
   var slot=typeof(CombatManager).GetField("_turnState",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
   if(slot.GetValue(CombatManager.Instance)!=null)throw new Exception("Never run over a live combat");
   try{
    var test=new Synergy();
    var turn=Activator.CreateInstance(slot.FieldType,test.state)!;
    slot.FieldType.GetProperty("IsStarting")!.SetValue(turn,false);
    slot.FieldType.GetProperty("IsInProgress")!.SetValue(turn,true);
    slot.SetValue(CombatManager.Instance,turn);
    if(model==null)await test.Case(name);else await test.Sweep(model,plus);
   }
   catch(Exception e){GD.Print("[Combo] ERROR "+name+" "+e);}
   finally{slot.SetValue(CombatManager.Instance,null);}
  }
  GD.Print("[Combo] finished");
  ((SceneTree)Godot.Engine.GetMainLoop()).Quit();
 }
}
public abstract partial class HeartLogic{
 internal int StanceForTest=>s.Stance;
 internal int DoneForTest=>s.Done;
}





