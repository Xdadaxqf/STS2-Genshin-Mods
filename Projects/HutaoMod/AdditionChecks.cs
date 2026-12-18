#if HU_TEST
using Godot;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
namespace HutaoMod;
static class AdditionChecks{
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);}
 static Player Make(CharacterModel w,ulong id=1){var p=Player.CreateForNewRun(w,UnlockState.all,id);p.InitializeSeed("PLUM");return p;}
 internal static async Task Visits(){
  var w=ModelDb.Character<Walnut>();
  var other=ModelDb.Character<MegaCrit.Sts2.Core.Models.Characters.Ironclad>();
  var events=ModelDb.AllSharedEvents.OfType<PlumVisit>().ToList();
  Check(events.Count==5,"registration "+events.Count);
  foreach(var source in events){
   var acts=source switch{LostLetter=>"0",SnowChime=>"01",PaperPair=>"1",OldLedger=>"12",_=>"2"};
   for(int route=0;route<5;route++){
    var p=Make(route==3?other:w);
    var run=RunState.CreateForTest([p]);
    var ev=source.ToMutable();
    for(int i=0;i<3;i++){
     run.CurrentActIndex=i;
     Check(ev.IsAllowed(run)==(route!=3&&acts.Contains(i.ToString())),"act "+i+source.Id);
    }
    run.CurrentActIndex=0;
    if(route==3){p=Make(other);run=RunState.CreateForTest([Make(w,2),p]);}
    if(route==4){p.Creature.SetCurrentHpInternal(1);await PlayerCmd.LoseGold(p.Gold,p);}
    else{
     p.Creature.SetCurrentHpInternal(route==1?25:50);
     await CardPileCmd.Add(run.CreateCard<HT018>(p),PileType.Deck);var card=run.CreateCard<HT007>(p);card.UpgradeInternal();await CardPileCmd.Add(card,PileType.Deck);
    }
    HarmonyLib.AccessTools.Property(typeof(RunManager),"CardSelectorStack").SetValue(RunManager.Instance,new CardSelectorStack(run));
    var selector=new TestCardSelector();using var stack=CardSelectorStack.SetTestSelector(selector);
    await ev.BeginEvent(p,null,false);
    Check(ev.CurrentOptions.Count==(ev is BeyondDoor||route==3&&ev is not SnowChime?2:3),"option count");
    Check(ev.CreateInitialPortrait()!=null,"portrait");
    foreach(var o in ev.CurrentOptions)Check(!(o.Title.GetFormattedText()+o.Description.GetFormattedText()).Contains("HUTAO_MOD"),"loc "+ev.Id);
    var choice=ev.CurrentOptions[ev is BeyondDoor?(route>=2?1:0):route==3?ev.CurrentOptions.Count-1:route==4?1:route];
    if(route==4){if(ev is PaperPair or OldLedger)Check(choice.IsLocked,"lock "+ev.Id);continue;}
    Check(!choice.IsLocked,"unexpected lock "+ev.Id+route);
    int gold=p.Gold,deck=p.Deck.Cards.Count;
    GD.Print("[HT] choice "+ev.Id+" "+route);
    if(route==1&&ev is PaperPair or OldLedger){await choice.Chosen();Check(!ev.IsFinished&&p.Gold==gold&&p.Deck.Cards.Count==deck,"cancel");choice=ev.CurrentOptions[1];selector.SetupForAsyncCardSelection().SetResult([p.Deck.Cards.OfType<HT007>().Single()]);}await choice.Chosen();if(ev is SnowChime bell&&route==0){var answer=ev.CurrentOptions[bell.AnswerIndex];await answer.Chosen();await answer.Chosen();}else await choice.Chosen();
    Check(ev.IsFinished,"finish");
    if(route>=2)Check(p.Gold==gold&&p.Deck.Cards.Count==deck,"leave");
    else if(route==0)Check(ev switch{
     LostLetter=>Player.FromSerializable(p.ToSerializable()).GetRelic<PlumHat>()?.Deliveries==2,
     SnowChime=>p.GetRelic<SpringBell>()!=null,
     PaperPair=>p.GetRelic<TwinPaper>()!=null&&p.Creature.MaxHp==76,
     OldLedger=>p.GetRelic<ParlorSeal>()!=null&&p.Deck.Cards.Count==deck,
     _=>p.GetRelic<ReturnKey>()!=null&&p.Creature.CurrentHp==30},"reward "+ev.Id);
    else Check(ev switch{
     LostLetter=>p.Gold==gold+30,
     SnowChime=>p.Gold==gold+12,
     PaperPair=>p.Gold==gold-70&&p.Deck.Cards.Count(x=>x.IsUpgraded)==2&&p.Deck.Cards.Count==deck+1,
     OldLedger=>p.Gold==gold+65&&p.Deck.Cards.Count==deck-1,
     _=>p.Gold==gold&&p.Creature.CurrentHp==47},"public "+ev.Id);
   }
  }
  for(int i=0;i<6;i++){
   var p=Make(i==0||i==3?w:other);
   var run=RunState.CreateForTest([p,Make(w,2)]);
   var ev=events.Single(e=>i<3?e is BeyondDoor:e is SnowChime).ToMutable();
   p.Creature.SetCurrentHpInternal(i==2?50:40);
   int gold=p.Gold;
   await ev.BeginEvent(p,null,false);
   await ev.CurrentOptions[0].Chosen();
   if(ev is SnowChime bell){
    await ev.CurrentOptions[(bell.AnswerIndex+(i==4?0:1))%3].Chosen();
    Check(p.GetRelic<SpringBell>()==null&&p.Gold==gold+(i==4?45:0),"guest or incorrect answer");
   }else Check(i switch{0=>p.GetRelic<ReturnKey>()!=null&&p.Creature.CurrentHp==40,1=>p.Creature.MaxHp==83,_=>p.Creature.CurrentHp==40&&p.Gold==gold+20},"mirror "+i);
  }
  GD.Print("[HT] 31 event cases PASS");
 }
}
#endif



