using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Runs;
namespace GeoMod;

public abstract class RoadEvent:ModEventTemplate {
 public override bool IsAllowed(IRunState runState)=>runState.Players.Any(p=>p.Character is Warden);
 public override string CustomInitialPortraitPath=>"res://GeoMod/"+GetType().Name+".ctex";

 public override bool IsShared=>false;
 protected abstract IReadOnlyList<EventOption> WardenOptions();
 protected sealed override IReadOnlyList<EventOption> GenerateInitialOptions(){
  var p=Owner!;
  if(p.Character is Warden){if(this is Ledger&&HeartLogic.Find(p) is {MintDebt:0} h)return [..WardenOptions(),Choice("CREDIT",async()=>{h.MintDebt=1;await PlayerCmd.GainGold(150,p);},[])];return WardenOptions();}
  bool Basic(CardModel card)=>card.Rarity==CardRarity.Basic&&card.IsRemovable;
  bool Up(CardModel card)=>card.IsUpgradable;

  bool ImproveSkill(CardModel card)=>Up(card)&&card.Type==CardType.Skill;
  async Task PickCard(Func<CardModel,bool> filter,bool remove=false){
   if(remove){
    var card=(await CardSelectCmd.FromDeckForRemoval(p,new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt,1),x=>filter(x))).Single();
    await CardPileCmd.RemoveFromDeck(card);
   }else{
    var card=(await CardSelectCmd.FromDeckGeneric(p,new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt,1),x=>filter(x))).Single();
    CardCmd.Upgrade(card);
   }
  }
  EventOption A(bool ok,Func<Task> grant)=>Choice("GOLD",grant,[],ok?null:"GUEST");
  EventOption B(Func<Task> grant)=>Choice("REST",grant,[]);
  var me=p.Creature;
  var leave=Leave("LEAVE");
  return this switch{
   Bell=>[A(p.Deck.Cards.Any(Basic),()=>PickCard(Basic,true)),B(()=>CreatureCmd.Heal(me,10)),leave],
   Kiln=>[A(p.Deck.Cards.Any(ImproveSkill),()=>PickCard(ImproveSkill)),B(()=>PlayerCmd.GainGold(54,p)),leave],
   Dial=>[A(p.Gold>=35&&p.Deck.Cards.Any(Up),async()=>{await PickCard(Up);await PlayerCmd.LoseGold(35,p);}),B(()=>CreatureCmd.GainMaxHp(me,3)),leave],
   _=>[A(me.CurrentHp>5,async()=>{await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(),me,5,ValueProp.Unblockable|ValueProp.Unpowered,null,null);await PlayerCmd.GainGold(96,p);}),B(async()=>{await PlayerCmd.GainGold(24,p);await CreatureCmd.Heal(me,6);}),leave]
  };
 }
 bool resolving;
 EventOption Choice(string key,Func<Task> grant,IEnumerable<IHoverTip> tips,string? locked=null){
  var text=InitialOptionKey(key);
  if(locked!=null)return new EventOption(this,null,new LocString("events",text+".title"),
   new LocString("events","GEO_MOD_LOCK_"+locked+".description"),text,tips);
  async Task Choose(){
   if(resolving||IsFinished)return;
   resolving=true;
   try{
    await grant();
    SetEventFinished(PageDescription(key));
   }finally{resolving=false;}
  }
  return new EventOption(this,Choose,text,tips);
 }
 protected EventOption RelicChoice<T>(string key,int price) where T:SealBase{
  string? reason=Owner!.GetRelic<T>()!=null?"OWNED":Owner!.Gold<price?"EMPTY":null;
  return Choice(key,async ()=>{
   if(Owner!.Gold<price||Owner!.GetRelic<T>()!=null)return;
   await RelicCmd.Obtain<T>(Owner);
   if(Owner!.GetRelic<T>()!=null)await PlayerCmd.LoseGold(price,Owner);
  },HoverTipFactory.FromRelic<T>(),reason);
 }
 protected EventOption CardChoice<T>(string key) where T:GeoCard=>
  Choice(key,async ()=>{await CardPileCmd.Add(Owner!.RunState.CreateCard<T>(Owner),PileType.Deck);},HoverTipFactory.FromCardWithCardHoverTips<T>());
 protected EventOption PotionChoice<T>(string key) where T:Vial=>
  Choice(key,async ()=>{if(Owner!.HasOpenPotionSlots)await PotionCmd.TryToProcure<T>(Owner);},[HoverTipFactory.FromPotion<T>()],Owner!.HasOpenPotionSlots?null:"FULL");
 protected EventOption Leave(string key)=>Choice(key,()=>Task.CompletedTask,[]);
}


