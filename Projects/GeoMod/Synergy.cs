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
  if(m.EnergyCost.CostsX)p.PlayerCombatState!.AllPiles.First(x=>x.Type==PileType.Play).AddInternal(m,silent:true);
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
  if(name.StartsWith("base")){
   await h.BeforeCombatStart();Eq("five draws",h.ModifyHandDraw(p,5),5);await h.AfterPlayerTurnStart(ctx,p);
   await Play<Rise>();
   switch(name){
    case "basePillar":await Play<Pillar03>();await Play<Pillar02>();await Play<Pillar06>();await Play<Pillar08>();break;
    case "baseJade":await Play<Jade01>();await Play<Jade08>();await Play<Jade06>();break;
    case "baseStar":await Play<Star03>();await Play<Star07>();await Play<Meteor>();await Play<GeoStrike>();break;
    case "baseSpear":await Play<Spear02>();await Play<Spear03>();await Play<Spear07>();await Play<Spear01>();break;
    case "basePact":await Play<Pact02>();await Play<Pact06>();await Play<GeoStrike>();await Play<Pact05>();break;
    case "baseLink":await Play<Link05>();await Play<Link08>();break;
   }
   await End();GD.Print($"[Balance] {name} damage={Damage} jade={h.ShieldValue} charge={h.DisplayAmount} contracts={h.DoneForTest} hp={p.Creature.CurrentHp}");return;
  }
  switch(name){
   case "oath":
    await h.BeforeCombatStart();await Play<Pact11>();Eq("promise pending",h.DoneForTest,0);await Play<Pact03>();Eq("promise income",h.DoneForTest,1);break;
   case "cross":
    await h.BeforeCombatStart();await Play<Pact02>();await Play<Pact11>();Eq("two attacks and promise",h.DoneForTest,2);break;
   case "craft":
    await h.BeforeCombatStart();await Play<Link07>();await Play<GeoGuard>();Eq("craft",h.DoneForTest,1);break;
   case "fair":
    await h.BeforeCombatStart();await Play<GeoGuard>();await Play<GeoStrike>();await Play<GeoGuard>();await Play<Pact01>();Eq("prior actions",h.DoneForTest,1);break;
   case "overflow":
    await h.BeforeCombatStart();await Play<Link10>();await Play<Pillar14>(true);
    await Play<Pillar05>(true);
    Eq("one excess under crown",Damage,5);Eq("growth under crown",p.Creature.GetPower<Badge03>()!.DisplayAmount,2);
    await Drink<SpireVial>();Eq("two excess under crown",Damage,21);
    Eq("capped under crown",h.PillarsForTest,3);break;
   case "pillar":
    Relic<Rock>();Relic<Seal>();Relic<Engine>();await h.BeforeCombatStart();
    await Drink<SpireVial>();await Play<Pillar03>();await Play<Pillar14>();
    int start=Damage;await Drink<Chime>();
    Eq("four pillars + growth + chime",Damage-start,126);Eq("resonance energy",h.DisplayAmount,12);
    await Drink<SpireVial>();
    Eq("overflow hits",Damage-start-126,41);
    Eq("overflow charge",h.DisplayAmount,14);
    Eq("growth shown",p.Creature.GetPower<Badge03>()!.DisplayAmount,5);
    Eq("capped",h.PillarsForTest,4);
    break;
   case "jade":
    Relic<Clay>();Relic<Lock>();await h.BeforeCombatStart();
    await Play<Jade15>();await Drink<JadeVial>();Eq("shield bonus",h.ShieldValue,59);
    await Play<Jade08>();Eq("double",h.ShieldValue,118);
    await Play<Jade06>(true);Eq("shatter",Damage,354);Eq("shield spent",h.ShieldValue,0);break;
   case "star":
    Relic<Amber>();Relic<Sun>();await h.BeforeCombatStart();
    await Play<Star10>(true);await Drink<Essence>();Eq("star energy",h.DisplayAmount,13);
    Eq("no premature star",h.Ready?1:0,0);await Drink<Essence>();await Play<Meteor>();Eq("sun meteor",Damage,135);Eq("meteor refund",h.DisplayAmount,13);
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
   case "choice":
    await h.BeforeCombatStart();
    var selector=new MegaCrit.Sts2.Core.TestSupport.TestCardSelector();
    var stackProp=typeof(RunManager).GetProperty("CardSelectorStack")!;
    var originalStack=RunManager.Instance.CardSelectorStack;
    var testStack=new MegaCrit.Sts2.Core.CardSelection.CardSelectorStack(p.RunState);
    stackProp.SetValue(RunManager.Instance,testStack);
    try{
     using var scope=testStack.UseSelector(p,selector);
     selector.PrepareToSelect(new int[]{0});await Play<Core>();
     selector.PrepareToSelect(new int[]{1});await Play<Core>(true);
    }
    finally{stackProp.SetValue(RunManager.Instance,originalStack);}
    var choices=p.PlayerCombatState!.Hand.Cards;
    Eq("rise cost",choices.OfType<Rise>().Single().EnergyCost.GetAmountToSpend(),1);
    Eq("ward cost",choices.OfType<Ward>().Single().EnergyCost.GetAmountToSpend(),1);
    Eq("ward upgrade",choices.OfType<Ward>().Single().IsUpgraded?1:0,1);
    Eq("rise exhaust",choices.OfType<Rise>().Single().CanonicalKeywords.Contains(CardKeyword.Exhaust)?1:0,1);
    Eq("rise ethereal",choices.OfType<Rise>().Single().CanonicalKeywords.Contains(CardKeyword.Ethereal)?1:0,1);
    Eq("ward exhaust",choices.OfType<Ward>().Single().CanonicalKeywords.Contains(CardKeyword.Exhaust)?1:0,1);
    Eq("ward ethereal",choices.OfType<Ward>().Single().CanonicalKeywords.Contains(CardKeyword.Ethereal)?1:0,1);
    Eq("choice no immediate shield",h.ShieldValue,15);break;
   case "seek":
   case "seekPlus":
    await h.BeforeCombatStart();
    var seekPiles=p.PlayerCombatState!;
    for(int j=0;j<6;j++)seekPiles.DrawPile.AddInternal(state.CreateCard<GeoGuard>(p),silent:true);
    var seekCard=state.CreateCard<Star09>(p);
    Eq("seek no exhaust "+name,seekCard.CanonicalKeywords.Contains(CardKeyword.Exhaust)?1:0,0);
    await Play<Star09>(name=="seekPlus");
    Eq("seek draws "+name,seekPiles.Hand.Cards.Count,name=="seekPlus"?5:3);
    Eq("seek charge "+name,h.DisplayAmount,name=="seekPlus"?6:4);break;
   case "chorus":
   case "random":
    var other=state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(),CombatSide.Enemy,null);
    state.AddCreature(other);other.Monster!.SetUpForCombat();other.Monster.RollMove([p.Creature]);
    other.SetMaxHpInternal(100000);other.SetCurrentHpInternal(100000);
    if(name=="chorus"){
     await h.BeforeCombatStart();
     async Task CastX(int x,bool plus){
      var m=state.CreateCard<Pillar18>(p);
      if(!m.EnergyCost.CostsX)throw new Exception("Missing X cost");
      m.EnergyCost.CapturedXValue=x;
      await Play(m,plus);
     }
     await CastX(0,false);Eq("X zero",Damage,0);
     await CastX(0,true);Eq("X zero upgraded",Damage+100000-other.CurrentHp,15);
     await h.BeforeCombatStart();
     int a=Damage,b=other.CurrentHp;
     await Play<Pillar17>();Eq("chorus overflow",Damage-a,5);Eq("second overflow",b-other.CurrentHp,5);
     await CastX(2,false);Eq("X two",Damage-a,40);
     await CastX(2,true);Eq("X two upgraded",Damage-a,90);
     Eq("second target",b-other.CurrentHp,90);Eq("refund once",h.DisplayAmount,18);
     break;
    }
    await h.BeforeCombatStart();await Drink<SpireVial>();await Drink<Chime>();
    Eq("nine single hits",Damage+100000-other.CurrentHp,45);Eq("target split",Damage>0&&Damage<45?1:0,1);
    await Play<Star05>(true);Eq("pillar energy",p.PlayerCombatState!.Energy,3);
    await Play<Star11>();Eq("impact stun",enemy.IsStunned&&other.IsStunned?1:0,1);
    break;
   case "stone":
    await h.BeforeCombatStart();await Drink<Fossil>();
    Eq("shrink",enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.ShrinkPower>(),1);
    var status=enemy.GetPower<Petrified>()!;
    GD.Print("[Combo] status "+status.Title.GetFormattedText()+" "+status.IsVisible);
    await Play<Star04>();Eq("potion petrify",Damage,90);
    await status.AfterSideTurnEnd(ctx,CombatSide.Enemy,[enemy]);
    await Play<Star04>();Eq("expired",Damage,120);break;
   case "loop":
    Relic<Sun>();await h.BeforeCombatStart();await Play<Star10>(true);await Play<Link10>();await Play<Star11>();
    int prev=h.DisplayAmount;await Play<Meteor>();Eq("double pulse net cost",prev-h.DisplayAmount,4);break;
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
    await Play<Pact10>();Eq("convert gold",p.Gold,200);Eq("convert shield",h.ShieldValue,27);break;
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
    Eq("patron draw",p.PlayerCombatState!.Hand.Cards.Count,3);Eq("patron energy",p.PlayerCombatState.Energy,2);break;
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
    Eq("hand",h.ModifyHandDraw(p,5),8);await h.AfterPlayerTurnStart(ctx,p);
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
  var cases="choice seek seekPlus chorus random overflow pillar jade star spear pact contract link stone loop full cash debt start draw reward chain late reflect oath cross craft fair basePillar baseJade baseStar baseSpear basePact baseLink".Split().Select(x=>(name:x,model:(CardModel?)null,plus:false)).ToList();
  if(System.Environment.GetEnvironmentVariable("GEO_QUICK")!="1")
  foreach(var model in ModelDb.Character<Warden>().CardPool.AllCards.Where(c=>c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare or CardRarity.Ancient))
   foreach(bool plus in new[]{false,true})cases.Add((model.GetType().Name,model,plus));
  if(System.Environment.GetEnvironmentVariable("CHECK_ANCIENTS")=="1")cases.RemoveAll(c=>c.model is not (PeakRain or StarCall or Link10));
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
 internal int PillarsForTest=>s.Pillars;
 internal int StanceForTest=>s.Stance;
 internal int DoneForTest=>s.Done;
}






