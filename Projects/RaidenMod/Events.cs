using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Runs;
namespace RaidenMod;
public abstract class EiEvent(int id):ModEventTemplate{
 public override bool IsAllowed(IRunState run)=>run.Players.Any(p=>p.Character is Narukami);
 public override string CustomInitialPortraitPath=>"res://RaidenMod/"+GetType().Name+".ctex";
 public override bool IsShared=>false;
 bool busy;
 protected override IReadOnlyList<EventOption> GenerateInitialOptions(){
  var p=Owner!;var me=p.Creature;var c=new ThrowingPlayerChoiceContext();
  EventOption Choice(string key,bool enabled,Func<Task> action){
   string stem=InitialOptionKey(key);
   if(!enabled)return new EventOption(this,null,new LocString("events",stem+".title"),new LocString("events","RAIDEN_MOD_LOCK.description"),stem,[]);
   async Task Pick(){
    if(busy||IsFinished)return;
    busy=true;
    try{await action();SetEventFinished(PageDescription(key));}finally{busy=false;}
   }
   return new EventOption(this,Pick,stem,[]);
  }
  if(p.Character is not Narukami)return [
   Choice("GOLD",true,()=>PlayerCmd.GainGold(35,p)),
   Choice("REST",true,()=>CreatureCmd.Heal(me,8)),
   Choice("LEAVE",true,()=>Task.CompletedTask)];
  async Task Gain<T>(bool plus=false) where T:CardModel{
   var x=p.RunState.CreateCard<T>(p);
   if(plus)CardCmd.Upgrade(x);
   await CardPileCmd.Add(x,PileType.Deck);
  }
  bool Attack(CardModel x)=>x.Type==CardType.Attack&&x.IsRemovable;
  bool Skill(CardModel x)=>x.Type==CardType.Skill&&x.IsUpgradable;
  Task Lose(int n)=>CreatureCmd.Damage(c,me,n,ValueProp.Unblockable|ValueProp.Unpowered,null,null);
  if(id==0)return [
   Choice("R0",p.GetRelic<Friend>()==null&&p.Deck.Cards.Any(Attack),async()=>{
    var chosen=(await CardSelectCmd.FromDeckForRemoval(p,new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt,1),Attack)).Single();
    await CardPileCmd.RemoveFromDeck(chosen);await RelicCmd.Obtain<Friend>(p);}),
   Choice("R1",me.CurrentHp>6&&p.Deck.Cards.Any(Skill),async()=>{
    var chosen=(await CardSelectCmd.FromDeckGeneric(p,new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt,1),Skill)).Single();
    CardCmd.Upgrade(chosen);await Lose(6);}),
   Choice("R2",true,()=>Task.CompletedTask)];
  if(id==1)return [
   Choice("R0",me.MaxHp>9&&p.GetRelic<Shell>()==null,async()=>{await CreatureCmd.LoseMaxHp(c,me,9,null);await RelicCmd.Obtain<Shell>(p);}),
   Choice("R1",me.MaxHp>7,async()=>{await CreatureCmd.LoseMaxHp(c,me,7,null);await Gain<Dream>(true);}),
   Choice("R2",true,()=>CreatureCmd.Heal(me,5))];
  if(id==2)return [
   Choice("R0",p.Gold>=55&&p.GetRelic<Milk>()==null,async()=>{await PlayerCmd.LoseGold(55,p);await RelicCmd.Obtain<Milk>(p);}),
   Choice("R1",p.Gold>=30,async()=>{await PlayerCmd.LoseGold(30,p);await CreatureCmd.Heal(me,15);}),
   Choice("R2",true,()=>Gain<Sit>())];
  return [
   Choice("R0",me.CurrentHp>6,async()=>{await Lose(6);await Gain<Seed>();}),
   Choice("R1",me.MaxHp>6&&p.GetRelic<Bookmark>()==null,async()=>{await CreatureCmd.LoseMaxHp(c,me,6,null);await RelicCmd.Obtain<Bookmark>(p);}),
   Choice("R2",true,()=>CreatureCmd.Heal(me,8))];
 }
}
