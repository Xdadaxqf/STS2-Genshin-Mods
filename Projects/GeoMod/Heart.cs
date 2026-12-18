using MegaCrit.Sts2.Core.Rooms;
namespace GeoMod;

[RegisterRelic(typeof(Seals))]
public sealed class ImperialHeart():HeartLogic(RelicRarity.Ancient);
public abstract partial class HeartLogic(RelicRarity rarity=RelicRarity.Starter):SealBase(rarity){
 internal static HeartLogic? Find(Player? p)=>p?.Relics.OfType<HeartLogic>().FirstOrDefault();
 sealed class Combat {
  public decimal Jade,Base=5,Growth,Thorn,Compound,Bonus,Armor,Climb,StarBonus,Pending,Retaliate;
  public int EchoPhase=-1; public int Pillars,Cap=3,Energy,Cost=20,Auto,Stance,Poise,Chain,Income,Echo,Gift,Wealth,Debt,Played,Done,Paid;
  public bool Chorus,PendingCore,Crown,Steady,Patron,Pardon,ScrollUsed,Boost,Flare,First=true;
  public readonly List<string> Deals=[];
  public int Attacks,Skills,GoldAtTurn,Met;
  public bool Traded;

 }
 Combat s=new();
 Creature Me=>Owner.Creature;
 ICombatState Battle=>Me.CombatState!;
 bool Has<T>() where T:RelicModel=>Owner.GetRelic<T>()!=null;
 public bool Ready=>s.Energy>=20;
 public override bool ShowCounter=>true;
 public override int DisplayAmount=>s.Energy;
 int Royal=>s.Crown?2:1;
 int Geo=>s.Boost?2:1;
 void Shield(decimal n)=>s.Jade=Math.Min(int.MaxValue,(n+s.Bonus)*Royal*Geo+s.Jade);
 void Charge(int n){s.Energy=Math.Min(20,s.Energy+n);InvokeDisplayAmountChanged();}
 int Place(int n){
  int kept=Math.Min(n,s.Cap-s.Pillars);
  s.Pillars+=kept;
  return n-kept;
 }
 public override Task BeforeCombatStart(){
  s=new(){GoldAtTurn=Owner.Gold};
  if(Has<Seal>())s.Cap++;
  if(Has<Sun>()){s.Cap++;s.Growth+=1;}
  if(Has<Rock>())s.Base+=2;
  if(Has<Lock>())s.Bonus+=5;
  if(Has<Helm>())s.Armor+=4;
  if(Has<Rope>())s.Stance+=3;
  if(Has<Lance>())s.Poise+=3;
  Place((this is ImperialHeart?2:1)+(Has<Sun>()?2:0));
  Shield((this is ImperialHeart?30:15)+(Has<Clay>()?5:0));
  Charge(Has<Amber>()?3:0);
  return Task.CompletedTask;
 }
 public override decimal ModifyHandDraw(Player p,decimal count)=>p==Owner?count+(Has<Moon>()?1:0)+(s.Crown?2:0)+(s.First&&Has<Lily>()?1:0):count;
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
   s.Jade=Math.Max(0,s.Jade-s.Pending);s.Pending=0;Refresh();if(opts.Effects)SovereignRig.Guard(MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(Me)?.Visuals,s.Jade,true);
  }
  return Task.CompletedTask;
 }
 internal decimal ShieldValue=>s.Jade;
 public override async Task AfterDamageReceived(PlayerChoiceContext c,Creature t,DamageResult result,ValueProp prop,Creature? from,CardModel? card){
  if(t==Me&&Me.IsDead)Say("defeat",true);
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
  if(Me.CombatState==null||Me.IsDead||Battle.HittableEnemies.Count==0&&!Battle.Enemies.Any(e=>e.Monster is Childe{Changing:true}))return;
  if(s.PendingCore&&await Add<Core>())s.PendingCore=false;
  if(Ready&&!Owner.PlayerCombatState!.Hand.Cards.Any(x=>x is Meteor))await Add<Meteor>();
 }
 public override async Task AfterPlayerTurnStart(PlayerChoiceContext c,Player p){
  if(p!=Owner)return;
  s.Played=s.Paid=s.Attacks=s.Skills=s.Met=0;s.GoldAtTurn=Owner.Gold;s.Traded=false;
  if(s.First&&Has<Wine>())await CreatureCmd.GainBlock(Me,8,ValueProp.Unpowered,null);
  s.First=false;
  if(s.Armor>0)Shield(s.Armor);
  s.Stance+=s.Poise;
  int e=s.Gift+(s.Crown?2:0)+(Has<Throne>()?1:0)-s.Debt;
  s.Debt=0;
  if(e>0)await PlayerCmd.GainEnergy(e,p);
  if(e<0)await PlayerCmd.LoseEnergy(-e,p);
  Charge((this is ImperialHeart?3:2)+s.Income);
  s.PendingCore=true;await Offer();Refresh();
 }
 public override async Task AfterCardPlayed(PlayerChoiceContext c,CardPlay play){
  if(play.Card.Owner!=Owner||Me.CombatState==null||Battle.HittableEnemies.Count==0&&!Battle.Enemies.Any(e=>e.Monster is Childe{Changing:true}))return;
  s.Played++;
  if(play.Card.Type==CardType.Attack)s.Attacks++;
  if(play.Card.Type==CardType.Skill)s.Skills++;
  s.Traded|=Owner.Gold!=s.GoldAtTurn;
  int count=s.Deals.RemoveAll(x=>x switch{
   "pact"=>s.Played>=4,"assault"=>s.Attacks>=2,"balance"=>s.Attacks>=1&&s.Skills>=1,"craft"=>s.Skills>=2,_=>false
  });
  s.Met+=count;
  if(s.Met>0||s.Traded)count+=s.Deals.RemoveAll(x=>x=="commerce");
  if(count>0&&Has<Moon>()&&s.Done==0){Charge(5);Shield(12);}
  s.Done+=count;MintDeals+=count;
  if(count>0)Fx("kept");
  for(int i=0;i<count;i++){
   int draw=Has<Nib>()?1:0;
   if(s.Patron&&s.Paid++<2){await PlayerCmd.GainEnergy(2*Royal,Owner);draw+=2;}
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
   if(failures>0)Fx("broken");
   if(failures>0)await CreatureCmd.Damage(c,Me,failures*8,ValueProp.Unblockable|ValueProp.Unpowered,Me);
  }
  if(!Me.IsDead&&Me.CombatState!=null)await Pulse(c,1+s.Auto);
  if(!s.Steady)s.Stance/=2;
  s.Jade=Math.Min(int.MaxValue,decimal.Floor(s.Jade*(100+s.Compound)/100));
  s.Flare=s.Pardon=s.Boost=false;Refresh();
 }
 public override Task AfterActEntered()=>GrantMilestones(Owner.RunState.CurrentActIndex);
 internal async Task GrantMilestones(int cleared){
  if(cleared>=1&&!Has<Throne>())await RelicCmd.Obtain<Throne>(Owner);
  if(cleared>=2&&!Has<Sun>())await RelicCmd.Obtain<Sun>(Owner);
  if(cleared>=3&&!Has<Moon>())await RelicCmd.Obtain<Moon>(Owner);
 }
 public override async Task AfterCombatVictory(CombatRoom room){
  Say("victory");
  if(Has<Invoice>())await PlayerCmd.GainGold(12,Owner);
  if(room.RoomType==RoomType.Boss)await GrantMilestones(Owner.RunState.CurrentActIndex+1);
  s=new();meter=null;
 }
 async Task Pulse(PlayerChoiceContext c,int rounds,int refundLimit=int.MaxValue,bool show=true,int overflow=0){
  for(int i=0;i<(overflow>0?overflow:rounds*Royal)&&(overflow>0||s.Pillars>0)&&!Me.IsDead&&Me.CombatState!=null&&Battle.HittableEnemies.Count>0;i++){
   if(i==0&&show&&refundLimit==int.MaxValue)Fx("pulse");
   int count=overflow>0?1:s.Pillars;foreach(var e in Battle.HittableEnemies)if(e.Monster is GoldFoe g)g.Pulse(s.Pillars);
   decimal damage=s.Base*Geo;
   int refund=Math.Min(refundLimit,count);
   Charge(refund);refundLimit-=refund;s.Base+=s.Growth;
   AdvanceBadge("grow",s.Growth);
   for(int j=0;j<count&&!Me.IsDead&&Me.CombatState!=null&&Battle.HittableEnemies.Count>0;j++){
    var victims=s.Chorus?Battle.HittableEnemies.ToArray():new[]{Owner.RunState.Rng.CombatTargets.NextItem(Battle.HittableEnemies)};
    foreach(var victim in victims){
     if(Me.IsDead||Me.CombatState==null)break;
     if(victim==null||victim.IsDead)continue;
     var hit=damage+(j==0&&Has<Engine>()?10*Geo:0);
     await CreatureCmd.Damage(c,victim,Math.Min(hit,100000000),ValueProp.Unpowered,Me);
    }
   }
  }
 }
}














