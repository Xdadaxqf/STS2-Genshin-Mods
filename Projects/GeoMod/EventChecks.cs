#if GEO_TEST
using Godot;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
namespace GeoMod;

internal static class EventChecks {
 static Player Make(CharacterModel hero,ulong id=1){
  var p=Player.CreateForNewRun(hero,UnlockState.all,id);p.InitializeSeed("GEOROAD");return p;
 }
 static void Require(bool ok,string note){if(!ok)throw new Exception(note);}
 internal static async Task Check(){
  var events=ModelDb.AllSharedEvents.OfType<RoadEvent>().ToList();
  GD.Print("[Road] shared="+events.Count);
  foreach(var row in new (Type ev,Type relic,int price,Type card,Type potion)[]{
   (typeof(Bell),typeof(Seal),85,typeof(Pillar06),typeof(Chime)),
   (typeof(Kiln),typeof(Helm),75,typeof(Jade06),typeof(JadeVial)),
   (typeof(Dial),typeof(Amber),55,typeof(Star04),typeof(Essence)),
   (typeof(Ledger),typeof(Nib),70,typeof(Spear15),typeof(Valor))}){
   for(int route=0;route<7;route++)try{
    var ev=events.Single(x=>x.GetType()==row.ev).ToMutable();
    var w=ModelDb.Character<Warden>();
    var p=Make(w);
    var run=RunState.CreateForTest([p]);
    Require(ev.IsAllowed(run),"eligibility");
    if(route==0){
     var other=ModelDb.Character<MegaCrit.Sts2.Core.Models.Characters.Ironclad>();
     Require(!ev.IsAllowed(RunState.CreateForTest([Make(other)])),"other character");
     Require(ev.IsAllowed(RunState.CreateForTest([Make(w),Make(other,2)])),"host");
     Require(ev.IsAllowed(RunState.CreateForTest([Make(other),Make(w,2)])),"guest");
     Require(!ev.IsAllowed(RunState.CreateForTest([Make(other),Make(other,2)])),"absent");
     Require(ev.CreateInitialPortrait()!=null,"portrait");
    }
    if(route==4)await PlayerCmd.LoseGold(150,p);
    if(route==5)p.AddRelicInternal(w.RelicPool.AllRelics.Single(r=>r.GetType()==row.relic).ToMutable(),silent:true);
    if(route==6)for(int j=0;j<3;j++)p.AddPotionInternal(ModelDb.Potion<Valor>().ToMutable(),silent:true);
    await ev.BeginEvent(p,null,false);
    Require(ev.CurrentOptions.Count==(ev is Ledger?5:4),"options="+ev.CurrentOptions.Count);
    var opt=ev.CurrentOptions[route<4?route:route==6?2:0];
    string text=ev.Title.GetFormattedText()+opt.Title.GetFormattedText()+opt.Description.GetFormattedText();
    Require(!text.Contains("GEO_MOD"),"localization "+text);
    Require(opt.IsLocked==(route>=4),"lock state");
    await opt.Chosen();await opt.Chosen();
    Require(ev.IsFinished==(route<4),"finished");
    if(route<4){
     var loaded=Player.FromSerializable(p.ToSerializable());
     Require(loaded.Gold==(route==0?150-row.price:150),"gold");
     Require(loaded.Relics.Count==(route==0?2:1)&& (route!=0||loaded.Relics.Any(x=>x.GetType()==row.relic)),"relic");
     Require(loaded.Deck.Cards.Count==(route==1?11:10)&&(route!=1||loaded.Deck.Cards.Any(x=>x.GetType()==row.card)),"deck");
     Require(loaded.PotionSlots.Count(x=>x!=null)==(route==2?1:0)&&(route!=2||loaded.PotionSlots.Any(x=>x?.GetType()==row.potion)),"potion");
     Require(ev.Description?.GetFormattedText().Contains("GEO_MOD")==false,"end text");
    }
    GD.Print($"[Road] PASS {row.ev.Name}/{route} {text}");
   }catch(Exception e){GD.Print($"[Road] FAIL {row.ev.Name}/{route} {e}");}
  }
  GD.Print("[Road] finished");
 }
}
#endif


