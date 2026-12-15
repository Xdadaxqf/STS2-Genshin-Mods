using MegaCrit.Sts2.Core.Rooms;
namespace GeoMod;

public abstract partial class HeartLogic():SealBase(RelicRarity.Starter){
 sealed class Combat {
  public decimal Jade,Base=5,Growth,Thorn,Compound,Bonus,Armor,Climb,StarBonus,Pending,Retaliate;
  public int Pillars,Cap=3,Energy,Cost=10,Auto,Stance,Poise,Chain,Income,Echo,Gift,Wealth,Debt,Played,Done,Paid;
  public bool PendingCore,Crown,Steady,Patron,Pardon,ScrollUsed,Boost,Flare,First=true;
  public readonly List<int> Deals=[];
  public readonly HashSet<Creature> Frozen=[];
 }
 Combat s=new();
 Creature Me=>Owner.Creature;
 ICombatState Battle=>Me.CombatState!;
 bool Has<T>() where T:RelicModel=>Owner.GetRelic<T>()!=null;
 public bool Ready=>s.Energy>=s.Cost;
 public override bool ShowCounter=>true;
 public override int DisplayAmount=>s.Energy;
 int Royal=>s.Crown?2:1;
 int Geo=>s.Boost?2:1;
 void Shield(decimal n)=>s.Jade=Math.Min(int.MaxValue,(n+s.Bonus)*Royal*Geo+s.Jade);
 void Charge(int n){s.Energy=Math.Min(20,s.Energy+n);InvokeDisplayAmountChanged();}
 void Place(int n)=>s.Pillars=Math.Min(s.Cap,s.Pillars+n);
 public override Task BeforeCombatStart(){
  s=new();
  if(Has<Seal>())s.Cap++;
  if(Has<Sun>())s.Cap++;
  if(Has<Rock>())s.Base+=2;
  if(Has<Lock>())s.Bonus+=5;
  if(Has<Helm>())s.Armor+=4;
  if(Has<Rope>())s.Stance+=3;
  if(Has<Lance>())s.Poise+=3;
  Place(Has<Sun>()?3:1);
  Shield(Has<Clay>()?20:15);
  Charge(Has<Amber>()?3:0);
  return Task.CompletedTask;
 }
 public override decimal ModifyHandDraw(Player p,decimal count)=>p==Owner?count+2+(Has<Moon>()?2:0)+(s.Crown?2:0)+(s.First&&Has<Lily>()?1:0):count;
 public override decimal ModifyDamageMultiplicative(Creature? t,decimal n,ValueProp prop,Creature? from,CardModel? card,CardPlay? play)
 =>from==Me&&card?.Type==CardType.Attack&&s.Jade>0?(Has<Throne>()?1.4m:1.2m):1;
 public override decimal ModifyHpLostAfterOsty(Creature t,decimal n,ValueProp prop,Creature? from,CardModel? card,DamagePreviewTiming timing){
  if(t!=Me||n<=0||from?.IsEnemy!=true||prop.HasFlag(ValueProp.Unblockable))return n;
  var saved=Math.Min(n,s.Jade);
  if(timing==DamagePreviewTiming.None&&saved>0){
   s.Pending=saved;
  }
  return n-saved;
 }
 public override Task AfterModifyingHpLostAfterOsty(){
  if(s.Pending>0){
   s.Retaliate=decimal.Floor(s.Jade*s.Thorn/100);
   s.Jade=Math.Max(0,s.Jade-s.Pending);s.Pending=0;Refresh();if(s.Jade==0)Fx("break");
  }
  return Task.CompletedTask;
 }
 internal decimal ShieldValue=>s.Jade;
 public override async Task AfterDamageReceived(PlayerChoiceContext c,Creature t,DamageResult result,ValueProp prop,Creature? from,CardModel? card){
  if(t!=Me||s.Retaliate<=0||from?.IsEnemy!=true)return;
  var n=s.Retaliate;s.Retaliate=0;
  if(!from.IsDead)await CreatureCmd.Damage(c,from,n,ValueProp.Unpowered,Me);
 }


 async Task<bool> Add<T>() where T:CardModel{
  var hand=Owner.PlayerCombatState!.Hand;
  if(hand.Cards.Count>=CardPile.MaxCardsInHand)return false;
  var card=Battle.CreateCard<T>(Owner);
  await CardPileCmd.AddGeneratedCardsToCombat([card],PileType.Hand,Owner);
  return hand.Cards.Contains(card);
 }
 async Task Offer(){
  if(Me.CombatState==null||Me.IsDead||Battle.HittableEnemies.Count==0)return;
  if(s.PendingCore&&await Add<Core>())s.PendingCore=false;
  if(Ready&&!Owner.PlayerCombatState!.Hand.Cards.Any(x=>x is Meteor))await Add<Meteor>();
 }
 public override async Task AfterPlayerTurnStart(PlayerChoiceContext c,Player p){
  if(p!=Owner)return;
  s.Frozen.Clear();s.Played=s.Paid=0;
  if(s.First&&Has<Wine>())await CreatureCmd.GainBlock(Me,8,ValueProp.Unpowered,null);
  s.First=false;
  if(s.Armor>0)Shield(s.Armor);
  s.Stance+=s.Poise;
  int e=s.Gift+(s.Crown?2:0)+(Has<Throne>()?1:0)-s.Debt;
  s.Debt=0;
  if(e>0)await PlayerCmd.GainEnergy(e,p);
  if(e<0)await PlayerCmd.LoseEnergy(-e,p);
  Charge(2+s.Income+(Has<Moon>()?3:0));
  s.PendingCore=true;await Offer();Refresh();
 }
 public override async Task AfterCardPlayed(PlayerChoiceContext c,CardPlay play){
  if(play.Card.Owner!=Owner||Me.CombatState==null||Battle.HittableEnemies.Count==0)return;
  s.Played++;
  int count=s.Deals.RemoveAll(x=>x<=s.Played);
  s.Done+=count;
  for(int i=0;i<count;i++){
   int draw=Has<Nib>()?1:0;
   if(s.Patron&&s.Paid++<2){await PlayerCmd.GainEnergy(Royal,Owner);draw+=2;}
   if(draw>0)await CardPileCmd.Draw(c,draw*Royal,Owner);
  }
  await Offer();Refresh();
 }
 public override async Task BeforeSideTurnEnd(PlayerChoiceContext c,CombatSide side,IEnumerable<Creature> participants){
  if(side!=CombatSide.Player||!participants.Contains(Me)||Me.IsDead)return;
  s.PendingCore=false;
  int failures=s.Deals.Count;s.Deals.Clear();
  if(failures>0&&!s.Pardon){
   if(Has<Scroll>()&&!s.ScrollUsed){failures--;s.ScrollUsed=true;}
   if(failures>0)await CreatureCmd.Damage(c,Me,failures*8,ValueProp.Unblockable|ValueProp.Unpowered,Me);
  }
  if(!Me.IsDead&&Me.CombatState!=null)await Pulse(c,1+s.Auto);
  if(!s.Steady)s.Stance/=2;
  s.Jade=Math.Min(int.MaxValue,decimal.Floor(s.Jade*(100+s.Compound)/100));
  s.Flare=s.Pardon=s.Boost=false;Refresh();
 }
 public override async Task AfterCombatVictory(CombatRoom room){
  if(Has<Invoice>())await PlayerCmd.GainGold(12,Owner);
  if(room.RoomType==RoomType.Boss){
   if(!Has<Throne>())await RelicCmd.Obtain<Throne>(Owner);
   else if(!Has<Sun>())await RelicCmd.Obtain<Sun>(Owner);
   else if(!Has<Moon>())await RelicCmd.Obtain<Moon>(Owner);
  }
  s=new();meter=null;
 }
 async Task Pulse(PlayerChoiceContext c,int rounds,int refundLimit=int.MaxValue){
  for(int i=0;i<rounds*Royal&&s.Pillars>0&&Me.CombatState!=null&&Battle.HittableEnemies.Count>0;i++){
   if(i==0)Fx("pulse");
   decimal n=(s.Base*s.Pillars+(Has<Engine>()?10:0))*Geo;
   int refund=Math.Min(refundLimit,s.Pillars);
   Charge(refund);refundLimit-=refund;s.Base+=s.Growth;
   await CreatureCmd.Damage(c,Battle.HittableEnemies.ToArray(),Math.Min(n,100000000),ValueProp.Unpowered,Me);
  }
 }
}






