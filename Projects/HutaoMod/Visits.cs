using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Runs;
namespace HutaoMod;

[RegisterSharedEvent] public sealed class LostLetter():PlumVisit(1,0,0);
[RegisterSharedEvent] public sealed class SnowChime():PlumVisit(2,0,1);
[RegisterSharedEvent] public sealed class PaperPair():PlumVisit(3,1,1);
[RegisterSharedEvent] public sealed class OldLedger():PlumVisit(4,1,2);
[RegisterSharedEvent] public sealed class BeyondDoor():PlumVisit(5,2,2);

public abstract class PlumVisit(int number,int first,int last):ModEventTemplate{
 public override bool IsShared=>false;
 public override string CustomInitialPortraitPath=>$"res://HutaoMod/E{number}.ctex";
 public override bool IsAllowed(IRunState run)=>run.CurrentActIndex>=first&&run.CurrentActIndex<=last&&run.Players.Any(p=>p.Character is Walnut);
 bool resolving,listening;
 int sound=-1;
#if HU_TEST
 internal int AnswerIndex=>sound;
#endif
 protected override Task BeforeEventStarted(bool finished){
  if(number==2&&!finished)sound=Rng.NextInt(0,3);
  return Task.CompletedTask;
 }
 void Listen(Player p){
  var answers=new List<EventOption>();
  for(int i=0;i<3;i++){
   int index=i;
   async Task Answer(){
    if(IsFinished||resolving)return;
    resolving=true;
    try{
     bool correct=index==sound;
     if(correct){
      if(p.Character is Walnut&&p.GetRelic<SpringBell>()==null)await RelicCmd.Obtain<SpringBell>(p);
      else await PlayerCmd.GainGold(45,p);
     }
     SetEventFinished(PageDescription(correct?"RIGHT":"WRONG"+sound));
    }finally{resolving=false;}
   }
   answers.Add(new EventOption(this,Answer,InitialOptionKey("SOUND"+i),[]));
  }
  SetEventState(PageDescription("CLUE"+sound),answers);
 }
 protected override IReadOnlyList<EventOption> GenerateInitialOptions(){
  var p=Owner!;
  var me=p.Creature;int mirrorGold=Math.Min(80,2*(me.CurrentHp-me.MaxHp/2));
  var choices=new List<EventOption>();
  void Add(string route,int price=0,int hp=0,Func<CardModel,bool>? filter=null,string action="",Func<Task>? reward=null,Func<bool>? owned=null){
   var text=InitialOptionKey(route);
   string? Locked(){
    if(route=="SPECIAL"&&number==4&&(p.Deck.Cards.Count(x=>x.Type==CardType.Attack)<3||p.Deck.Cards.Count(x=>x.Type==CardType.Skill)<3||!p.Deck.Cards.Any(x=>x.Type==CardType.Power)))return "HT_BALANCE";
    
    
    if(owned?.Invoke()==true)return "HT_OWNED";
    if(hp>0&&me.CurrentHp<=hp)return "HT_HP";
    if(hp<0&&me.MaxHp<=-hp)return "HT_MAX";
    if(p.Gold<price)return "HT_GOLD";
    if(filter!=null&&!p.Deck.Cards.Any(x=>filter(x)))return "HT_CARD";
    if(action=="heal"&&me.CurrentHp>=me.MaxHp)return "HT_FULL";
    return null;
   }
   if(Locked() is {} reason){
    choices.Add(new EventOption(this,null,new LocString("events",text+".title"),new LocString("events",reason),text,[]));return;
   }
   async Task Choose(){
    if(resolving||listening||IsFinished||Locked()!=null)return;
    resolving=true;
    try{
     if(number==2&&route=="SPECIAL"){listening=true;Listen(p);return;}
     CardModel? selected=null;
     if(filter!=null){
      var prompt=action switch{"remove"=>CardSelectorPrefs.RemoveSelectionPrompt,"copy"=>new LocString("events","HT_COPY"),_=>CardSelectorPrefs.UpgradeSelectionPrompt};
      var prefs=new CardSelectorPrefs(prompt,1){Cancelable=true,RequireManualConfirmation=true};
      selected=(await CardSelectCmd.FromDeckGeneric(p,prefs,x=>filter(x))).SingleOrDefault();
      if(selected==null||!p.Deck.Cards.Contains(selected)||!filter(selected)||Locked()!=null){
       SetEventState(InitialDescription,GenerateInitialOptions());return;
      }
     }
     if(price>0)await PlayerCmd.LoseGold(price,p);
     if(hp>0)await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(),me,hp,ValueProp.Unblockable|ValueProp.Unpowered,null,null);
     if(hp<0)await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(),me,-hp,null);
     if(selected!=null){
      if(action=="remove")await CardPileCmd.RemoveFromDeck(selected);
      else if(action=="copy")await CardPileCmd.Add(p.RunState.LoadCard(selected.ToSerializable(),p),PileType.Deck);
      else CardCmd.Upgrade(selected);
     }
     if(reward!=null)await reward();
     SetEventFinished(PageDescription(route));
    }finally{resolving=false;}
   }
   if(number==5&&route is "SPECIAL" or "PUBLIC" or "GUEST"){
    var desc=new LocString("events",text+".description");
    if(route=="GUEST")desc.Add("Gold",mirrorGold);desc.Add("Life",route!="PUBLIC"?me.CurrentHp-hp:Math.Min(me.CurrentHp+22,me.MaxHp-me.CurrentHp));
    choices.Add(new EventOption(this,Choose,new LocString("events",text+".title"),desc,text,[]));
   }else choices.Add(new EventOption(this,Choose,text,[]));
  }
  bool special=p.Character is Walnut;
  switch(number){
   case 1:
    if(special&&HatBase.Find(p) is {} hat)Add("SPECIAL",reward:()=>{hat.TakeLetter();return Task.CompletedTask;});
    Add("PUBLIC",reward:()=>PlayerCmd.GainGold(30,p));break;
   case 2:
    Add("SPECIAL");Add("PUBLIC",reward:()=>PlayerCmd.GainGold(12,p));break;
   case 3:
    if(special)Add("SPECIAL",hp:-4,reward:()=>RelicCmd.Obtain<TwinPaper>(p),owned:()=>p.GetRelic<TwinPaper>()!=null);
    Add("PUBLIC",70,filter:x=>x.Rarity==CardRarity.Common,action:"copy");break;
   case 4:
    if(special)Add("SPECIAL",reward:()=>RelicCmd.Obtain<ParlorSeal>(p),owned:()=>p.GetRelic<ParlorSeal>()!=null);
    Add("PUBLIC",filter:x=>x.IsRemovable&&x.Type==CardType.Attack&&x.Rarity!=CardRarity.Basic,action:"remove",reward:()=>PlayerCmd.GainGold(65,p));break;
   case 5:
    
    if(2*me.CurrentHp==me.MaxHp){
     if(special&&p.GetRelic<ReturnKey>()==null)Add("MATCH",reward:()=>RelicCmd.Obtain<ReturnKey>(p));
     else Add("STILL",reward:()=>CreatureCmd.GainMaxHp(me,3));
    }else if(2*me.CurrentHp>me.MaxHp){
     if(special&&p.GetRelic<ReturnKey>()==null)Add("SPECIAL",hp:me.CurrentHp-Math.Max(1,me.MaxHp-me.CurrentHp),reward:()=>RelicCmd.Obtain<ReturnKey>(p));
     else Add("GUEST",hp:me.CurrentHp-Math.Max(1,me.MaxHp/2),reward:()=>PlayerCmd.GainGold(mirrorGold,p));
    }
    if(2*me.CurrentHp<me.MaxHp)Add("PUBLIC",reward:()=>CreatureCmd.Heal(me,Math.Min(22,me.MaxHp-2*me.CurrentHp)));break;
  }
  Add("LEAVE");return choices;
 }
}



