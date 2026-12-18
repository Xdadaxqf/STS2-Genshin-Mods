namespace HutaoMod;

public abstract class Keepsake(int icon,RelicRarity rarity):ModRelicTemplate{
 public override RelicRarity Rarity=>rarity;
 public override string CustomIconPath=>$"res://HutaoMod/R{icon:00}.ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 public override string CustomIconOutlinePath=>CustomIconPath;
}
[RegisterRelic(typeof(PlumRelics))] public sealed class RedBeads():Keepsake(2,RelicRarity.Common);
[RegisterRelic(typeof(PlumRelics))] public sealed class WhitePin():Keepsake(3,RelicRarity.Uncommon);
[RegisterRelic(typeof(PlumRelics))] public sealed class EarlyVase():Keepsake(4,RelicRarity.Common);
[RegisterRelic(typeof(PlumRelics))] public sealed class SpringBell():Keepsake(5,RelicRarity.Uncommon);
[RegisterRelic(typeof(PlumRelics))] public sealed class LaughingPurse():Keepsake(6,RelicRarity.Shop);
[RegisterRelic(typeof(PlumRelics))] public sealed class HomaStaff():Keepsake(7,RelicRarity.Rare){
 public override async Task AfterObtained()=>await CreatureCmd.GainMaxHp(Owner.Creature,6);
}
[RegisterRelic(typeof(PlumRelics))] public sealed class TwinPaper():Keepsake(8,RelicRarity.Event);
[RegisterRelic(typeof(PlumRelics))] public sealed class ParlorSeal():Keepsake(9,RelicRarity.Event);
[RegisterRelic(typeof(PlumRelics))] public sealed class ReturnKey():Keepsake(10,RelicRarity.Event);

public abstract partial class HatBase{
 bool firstTurn,beads,pin,carryDance,purse,carryDraw,key,carryKey,seal,staff;
 CardType? previousPaid;
 bool Has<T>() where T:Keepsake=>Owner.GetRelic<T>()!=null;
 public override decimal ModifyDamageAdditive(Creature? target,decimal amount,ValueProp props,Creature? dealer,CardModel? cardSource,CardPlay? cardPlay){
  return !staff&&dealer==Me&&cardSource?.Type==CardType.Attack&&target?.Side==CombatSide.Enemy&&
    Low&&Has<HomaStaff>()&&props.HasFlag(ValueProp.Move)?6:0;
 }
 public override Task AfterModifyingDamageAmount(CardModel? cardSource){
  staff=true;return Task.CompletedTask;
 }
 void ResetKeepsakes(){
  firstTurn=true;watching=false;
  beads=pin=carryDance=purse=carryDraw=key=carryKey=false;
 }
 async Task OpenTurn(PlayerChoiceContext c){
  seal=staff=false;previousPaid=null;
  watching=firstTurn&&Deliveries>0;if(firstTurn){broken=false;
   firstTurn=false;
   if(Has<EarlyVase>()&&Foes.MaxBy(x=>x.CurrentHp) is {} target)await Mark(c,target);
   if(Has<TwinPaper>())await Ghost(2,0);
  }
  if(carryDance){carryDance=false;Dance=Math.Min(3,Dance+1);}
  if(carryDraw){carryDraw=false;await CardPileCmd.Draw(c,1,Owner);}
  if(carryKey)await Unlock(c);
 }
 async Task Unlock(PlayerChoiceContext c){
  carryKey=false;
  await PlayerCmd.GainEnergy(1,Owner);
  await CardPileCmd.Draw(c,1,Owner);
 }
 public override async Task AfterCurrentHpChanged(Creature target,decimal delta){
  if(target==Me&&Me.CombatState!=null&&CombatManager.Instance.IsInProgress)await RefreshLife(new ThrowingPlayerChoiceContext());
  if(target!=Me||delta<=0||Low||Me.CurrentHp-delta>Me.MaxHp/2||key||!Has<ReturnKey>()||
     Me.CombatState==null||!CombatManager.Instance.IsInProgress)return;
  key=true;
  if(Me.CombatState.CurrentSide==Me.Side)await Unlock(new ThrowingPlayerChoiceContext());
  else carryKey=true;
 }
 async Task RecordPlay(PlayerChoiceContext c,CardPlay play){
  if(play.Card is LittleGhost&&!purse&&Has<LaughingPurse>()){
   purse=true;await PlayerCmd.GainGold(3,Owner);
  }
  var prior=previousPaid;
  previousPaid=play.Resources.EnergySpent>0?play.Card.Type:null;
  if(!seal&&prior!=null&&previousPaid!=null&&prior!=previousPaid&&Has<ParlorSeal>()){
   seal=true;await Block(4);
  }
 }
}


public abstract partial class HatBase{
 [MegaCrit.Sts2.Core.Saves.Runs.SavedProperty] public int Deliveries{get;set;}
 bool watching,broken;
 public override bool ShowCounter=>Deliveries>0;
 public override int DisplayAmount=>Deliveries;
 internal void TakeLetter(){Deliveries=2;InvokeDisplayAmountChanged();}
 public override async Task AfterCombatVictory(MegaCrit.Sts2.Core.Rooms.CombatRoom room){
  if(Deliveries<=0||Me.IsDead)return;
  Deliveries--;InvokeDisplayAmountChanged();
  await PlayerCmd.GainGold(broken?15:40,Owner);
 }
}


