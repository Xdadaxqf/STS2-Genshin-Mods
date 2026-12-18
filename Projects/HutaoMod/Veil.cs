namespace HutaoMod;

[RegisterCard(typeof(PlumCards))]
public sealed class ButterflyVeil():ModCardTemplate(1,CardType.Skill,CardRarity.Token,TargetType.Self,false){
 public override CardPoolModel Pool=>ModelDb.CardPool<PlumCards>();
 public override string CustomPortraitPath=>"res://HutaoMod/ButterflyVeil.ctex";
 public override int MaxUpgradeLevel=>0;
 public override IEnumerable<CardKeyword> CanonicalKeywords=>[CardKeyword.Retain,CardKeyword.Exhaust];
 protected override bool IsPlayable=>!IsMutable||Owner==null||HatBase.Find(Owner)?.CanVeil==true;
 protected override Task OnPlay(PlayerChoiceContext c,CardPlay p)=>HatBase.Find(Owner)?.ActivateVeil(c)??Task.CompletedTask;
#if HU_TEST
 internal Task TestCast(PlayerChoiceContext c)=>OnPlay(c,null!);
#endif
}
[RegisterPower] public sealed class VeilStock():PlumStatus(90);
[RegisterPower] public sealed class VeilProgress():PlumStatus(91);
[RegisterPower] public sealed class VeilGuard():PlumStatus(92){
 public override decimal ModifyDamageMultiplicative(Creature? target,decimal amount,ValueProp props,Creature? dealer,CardModel? cardSource,CardPlay? cardPlay)
 =>target==Owner&&dealer?.Side==CombatSide.Enemy&&props.HasFlag(ValueProp.Move)&&!props.HasFlag(ValueProp.Unpowered)?.5m:1m;
}
public abstract partial class HatBase {
 internal int Veils,VeilPaid;
 bool veilUsed,issued;
 internal bool CanVeil=>Veils>0&&!veilUsed&&!Me.IsDead;
 void ResetVeil(){Veils=VeilPaid=0;veilUsed=issued=false;}
 async Task EarnVeil(PlayerChoiceContext c,int cost){
  if(Veils>=2)return;
  if(cost==0)Veils++;
  else{
   VeilPaid+=cost;Veils=Math.Min(2,Veils+VeilPaid/6);VeilPaid%=6;
  }
  if(Veils==2)VeilPaid=0;
  await Show<VeilProgress>(c,VeilPaid,Me);
  await Show<VeilStock>(c,Veils,Me);
 }
 async Task OfferVeil(){
  if(!CanVeil||issued||Me.CombatState is not {} state||Owner.PlayerCombatState is not {} pc)return;
  if(pc.Hand.Cards.Any(x=>x is ButterflyVeil)){issued=true;return;}
  if(pc.Hand.Cards.Count>=CardPile.MaxCardsInHand)return;
  issued=true;
  await CardPileCmd.AddGeneratedCardToCombat(state.CreateCard<ButterflyVeil>(Owner),PileType.Hand,Owner);
 }
 internal async Task ActivateVeil(PlayerChoiceContext c){
  if(!CanVeil)return;
  veilUsed=true;Veils--;
  bool danger=Life.Tier(Me)==2;
  await Show<VeilStock>(c,Veils,Me);
  await Show<VeilGuard>(c,1,Me);
  if(danger)await Block(8);
  PlumFx.Emit(Me,"shore");
 }
 async Task StartVeil(PlayerChoiceContext c){
  veilUsed=issued=false;
  await Show<VeilGuard>(c,0,Me);
 }
}
