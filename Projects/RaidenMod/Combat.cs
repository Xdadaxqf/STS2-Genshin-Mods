global using MegaCrit.Sts2.Core.CardSelection;
global using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
namespace RaidenMod;
public abstract class EiCard(int index,int cost,CardType type,CardRarity rarity,TargetType target)
 :ModCardTemplate(cost,type,rarity,target,index!=4){
 protected override IEnumerable<IHoverTip> AdditionalHoverTips=>Terms.For(index);
 public int Index=>index;
 public override string CustomPortraitPath=>"res://RaidenMod/"+GetType().Name+".ctex";
 public override CardPoolModel Pool=>ModelDb.CardPool<StormCards>();
 protected override HashSet<CardTag> CanonicalTags=>index switch{0=>[CardTag.Strike],1=>[CardTag.Defend],_=>base.CanonicalTags};
 public override IEnumerable<CardKeyword> CanonicalKeywords=>index switch{
  4=>[CardKeyword.Exhaust,CardKeyword.Ethereal],6 or 12 or 23 or 46=>[CardKeyword.Exhaust],_ when NewRules.Exhaust(index)=>[CardKeyword.Exhaust],_=>[]};
  protected override bool IsPlayable=>index switch{4=>EngineRelic.Find(Owner)?.Ready==true,53=>EngineRelic.Find(Owner)?.DisplayAmount>=2,63=>EngineRelic.Find(Owner)?.Eyes>=2,_=>true};
 static decimal TriggerMultiplier(CardModel card,Creature? _){
  if(!card.IsMutable||EngineRelic.Find(card.Owner) is not {} m)return 0m;
  return m.Triggers+m.SpareEyes;
 }
 static decimal ChargeMultiplier(CardModel card,Creature? _){
  if(!card.IsMutable||card is not EiCard e||EngineRelic.Find(card.Owner) is not {} m)return 0m;
  return m.Multiplier(e.Index);
 }
 protected override IEnumerable<DynamicVar> CanonicalVars=>index==42?
  [new CalculationBaseVar(16m),new ExtraDamageVar(5m),
   new CalculatedDamageVar(ValueProp.Move).WithMultiplier(TriggerMultiplier)]
  :index is 4 or 47?
  [new CalculationBaseVar(index==4?0m:11m),new ExtraDamageVar(index==4?1m:5m),
   new CalculatedDamageVar(ValueProp.Move).WithMultiplier(ChargeMultiplier)]
  :base.CanonicalVars;
 protected override void AddExtraArgsToDescription(MegaCrit.Sts2.Core.Localization.LocString description){
  base.AddExtraArgsToDescription(description);
  var engine=IsMutable?EngineRelic.Find(Owner):null;
  if(index==4){
   description.Add("Scope",engine?.DisplayAmount==9?"全体":"单体");
   description.Add("Chain",engine?.CanChain==true?"连斩就绪，返还2点愿力。":"");
  }
  if(index==11)description.Add("Bank",engine?.Bank??0);
  if(index is 27 or 45 or 57 or 59 or 61 or 80)
   description.Add("Total",EngineRelic.Total(this,engine));
 }
 protected override void OnUpgrade(){
  if(index==47)DynamicVars.CalculationBase.UpgradeValueBy(4m);
  if(index==42){
   DynamicVars.CalculationBase.UpgradeValueBy(6m);
   DynamicVars.ExtraDamage.UpgradeValueBy(2m);
  }
 }
 internal Task Execute(PlayerChoiceContext c,CardPlay p)=>OnPlay(c,p);
 protected override async Task OnPlay(PlayerChoiceContext c,CardPlay p){
  if(EngineRelic.Find(Owner) is {} m)await m.Run(c,p,this);
 }
}
public abstract class EiRelic(RelicRarity rarity):ModRelicTemplate{
 public override RelicRarity Rarity=>rarity;
 public override string CustomIconPath=>"res://RaidenMod/"+GetType().Name+".ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 public override string CustomIconOutlinePath=>CustomIconPath;
}
public abstract partial class EngineRelic(RelicRarity rarity=RelicRarity.Starter):EiRelic(rarity){
 internal static EngineRelic? Find(Player? player)=>player?.Relics.OfType<EngineRelic>().FirstOrDefault();
 bool Refined=>this is EternalMusou;
 sealed class State{
  public int armorHits,craneDraw,tigerNext,followUp;
  public int dreams,wrathCharge,glowEyes,nextEnergy,storedDamage,slashes,nextCharge,revolve,attacks,raven,stars,iris,seasons,seasonEyes,butterfly,butterflyDraw,starEnergy,tiger,cascade,bastion;
  public bool revolved;
  public int charge,eye,counter,wheel,dream,omen,screen,wide,shadow,shadowCharge,seed,still,wrath,energy,triggers,before,afterglow,eternity;
  public bool used,meal,saved,bookmark,firstCounter,duel,paid,pending,busy;
  public CardModel? stored,returned;
  public int StoredCount=>stored==null?0:1;
 }
 State s=new();
 Creature Me=>Owner.Creature;
 ICombatState Battle=>Me.CombatState!;
 bool Has<T>() where T:RelicModel=>Owner.GetRelic<T>()!=null;
 public bool Ready=>s.charge>=(Has<Shell>()?9:3);
 public override bool ShowCounter=>true;
 public override int DisplayAmount=>s.charge;
 internal int FullHit=>(Has<TideGuard>()?108:72)+s.storedDamage;
 internal CardModel? StoredCard=>s.stored;
 internal int Bank=>s.storedDamage;
 internal bool CanChain=>!s.used&&(s.triggers>0||s.charge>=6)&&s.charge>=3&&s.charge<9&&Ready;
 internal int Multiplier(int index)=>index==47?Math.Min(6,s.counter):s.charge==9?FullHit:5*s.charge;
 internal static int Total(EiCard card,EngineRelic? engine){
  var state=engine?.s;
  int N(int a,int b)=>card.IsUpgraded?b:a;
  return card.Index switch{
   27=>N(21,28)*(state?.returned==card?2:1),
   45=>N(25,33)*(state?.returned!=null?2:1),
   57=>N(28,36)+12*Math.Min(4,state?.slashes??0),
   59=>N(7,10)+(state?.attacks>0?5:0),
   61=>N(6,8)+(state?.eye>0?3:0),
   80=>N(11,15)+(state?.counter>0?14:0),_=>0
  };
 }
 internal int SpareEyes=>Math.Clamp(s.eye-1,0,2);
 internal int Triggers=>s.triggers;
 internal int Eyes=>s.eye;
 internal int Counters=>s.counter;
 void Refresh(){
  UpdateVisible();Owner.PlayerCombatState?.RecalculateCardValues();InvokeDisplayAmountChanged();
  var root=MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(Me)?.Visuals;
  if(root!=null){Narukami.ShowRing(root,s.charge);MagatsuRig.Switch(root,s.wrath>0);}
 }
 void Charge(int n){
  int total=s.charge+n;
  if(s.dream>0&&total>9)s.storedDamage=Math.Min(144*s.dreams,s.storedDamage+12*s.dreams*(total-9));
  s.charge=Math.Clamp(total,0,9);
  Refresh();
 }
 public override Task BeforeCombatStart(){s=new(){charge=Refined?4:2,eye=(Refined?4:2)+(Has<Grass>()?2:0)};Refresh();return Task.CompletedTask;}
 public override Task AfterCombatEnd(CombatRoom room){MagatsuRig.Switch(MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(Me)?.Visuals,false);s=new();InvokeDisplayAmountChanged();return Task.CompletedTask;}
 public override async Task AfterCombatVictory(CombatRoom room){
  if(room.RoomType!=RoomType.Boss)return;
  if(!Has<StormCrown>())await RelicCmd.Obtain<StormCrown>(Owner);
  else if(!Has<TideGuard>())await RelicCmd.Obtain<TideGuard>(Owner);
  else if(!Has<WishHalo>())await RelicCmd.Obtain<WishHalo>(Owner);
 }
 public override decimal ModifyMaxEnergy(Player player,decimal amount)=>player==Owner?amount+(Has<Shell>()?1:0)+(Has<StormCrown>()?1:0):amount;
 public override decimal ModifyHandDraw(Player player,decimal count)=>player==Owner&&Has<WishHalo>()?count+2:count;
 public override Task AfterEnergySpent(CardModel card,int amount){
  if(card.Owner==Owner){
   s.before=s.charge;
   Charge(amount);
   if(amount>=2&&!s.paid){s.paid=true;Charge(s.wheel);}
  }
  return Task.CompletedTask;
 }
 public override bool TryModifyEnergyCostInCombat(CardModel card,decimal originalCost,out decimal modifiedCost){
  bool free=card is Chase&&card.Owner==Owner&&s.triggers>0&&originalCost>0;
  modifiedCost=free?0:originalCost;return free;
 }
 bool Space=>Owner.PlayerCombatState!.Hand.Cards.Count<CardPile.MaxCardsInHand;
 async Task Add(CardModel card)=>await CardPileCmd.AddGeneratedCardsToCombat([card],PileType.Hand,Owner);
 async Task Offer(PlayerChoiceContext c){
  if(s.busy||Me.IsDead||Me.CombatState==null||Battle.HittableEnemies.Count==0||!Space)return;
  s.busy=true;
  try{
   if(s.pending&&s.stored is {} card){
    s.pending=false;s.returned=card;s.stored=null;
    card.EnergyCost.AddThisTurn(-1);
    await CardPileCmd.Add(card,PileType.Hand);
    int extraDraw=s.craneDraw+s.butterflyDraw;
    s.craneDraw=0;
    if(s.butterfly>0){
     if(card.Type==CardType.Skill)await CreatureCmd.GainBlock(Me,s.butterfly,ValueProp.Unpowered,null);
     if(card.Type==CardType.Attack)s.followUp+=s.butterfly;
    }
    if(extraDraw>0)await CardPileCmd.Draw(c,extraDraw,Owner);
    if(s.shadow>0){Charge(s.shadowCharge);await CreatureCmd.GainBlock(Me,s.shadow,ValueProp.Unpowered,null);}
    if(s.seed>0&&Space&&card.Type is CardType.Attack or CardType.Skill){
     s.seed--;await Copy(card,true);
    }
   }
   if(Ready&&Space&&!Owner.PlayerCombatState!.Hand.Cards.Any(x=>x is MusouSlash))await Add(Battle.CreateCard<MusouSlash>(Owner));
  }finally{s.busy=false;}
 }
 async Task Copy(CardModel card,bool free){
  var temp=card.CreateDupe(Owner);
  if(free)temp.SetToFreeThisTurn();
  temp.AddKeyword(CardKeyword.Ethereal);temp.AddKeyword(CardKeyword.Exhaust);
  await Add(temp);
 }
 public override async Task AfterPlayerTurnStart(PlayerChoiceContext c,Player p){
  if(p!=Owner)return;
  s.used=s.paid=s.duel=s.firstCounter=false;
  s.followUp=s.tigerNext;s.tigerNext=s.armorHits=0;
  s.revolved=false;s.slashes=s.attacks=s.cascade=s.screen=s.triggers=0;s.returned=null;Owner.PlayerCombatState?.RecalculateCardValues();
  
  if(s.counter>0&&s.bastion>0){int stacks=Math.Min(s.counter,s.bastion);Charge(stacks);await CreatureCmd.GainBlock(Me,3*stacks,ValueProp.Unpowered,null);}
  if(s.nextCharge>0){Charge(s.nextCharge);s.nextCharge=0;}
  if(Has<WishHalo>())Charge(3);
  s.eye+=s.omen+(Has<StormCrown>()?2:0);s.pending=s.stored!=null;
  if(s.energy>0){await PlayerCmd.GainEnergy(s.energy,p);s.energy=0;}
  await Offer(c);Refresh();await Sync(c);
 }
 public override async Task AfterCardPlayed(PlayerChoiceContext c,CardPlay play){
  if(play.Card.Owner!=Owner||Me.CombatState==null||Battle.HittableEnemies.Count==0)return;
  if(play.Card.Type==CardType.Attack)s.attacks++;
  if(play.Card.Type==CardType.Attack&&s.eye>0){
   s.eye--;s.triggers++;Owner.PlayerCombatState?.RecalculateCardValues();
   var foes=Battle.HittableEnemies.ToArray();
   var target=play.Target!=null&&foes.Contains(play.Target)?play.Target:Owner.RunState.Rng.CombatTargets.NextItem(foes);
   foreach(var foe in s.triggers<=s.wide?foes:[target!])
    if(foe!=null&&!foe.IsDead){EiMotion.Strike(foe,false,true);await CreatureCmd.Damage(c,foe,6+s.iris,ValueProp.Unpowered,Me);}
   if(s.triggers==1&&s.raven>0)await CreatureCmd.GainBlock(Me,s.raven,ValueProp.Unpowered,null);
   if(s.triggers%3==0&&s.stars>0){Charge(s.stars);await PlayerCmd.GainEnergy(s.starEnergy,Owner);await CardPileCmd.Draw(c,s.starEnergy,Owner);}
   if(s.armorHits>0){s.armorHits--;await CreatureCmd.GainBlock(Me,3,ValueProp.Unpowered,null);}
   if(s.screen>0)await CreatureCmd.GainBlock(Me,s.screen,ValueProp.Unpowered,null);
   if(play.Card is Swift||s.triggers==3&&Has<Feather>())await CardPileCmd.Draw(c,(play.Card is Swift?1:0)+(s.triggers==3&&Has<Feather>()?1:0),Owner);
  }
  if(play.Card.Type==CardType.Attack&&s.followUp>0){
   int bonus=s.followUp;s.followUp=0;
   var foes=Battle.HittableEnemies.ToArray();
   if(foes.Length>0){
    var target=play.Target!=null&&foes.Contains(play.Target)?play.Target:Owner.RunState.Rng.CombatTargets.NextItem(foes);
    if(target!=null&&!target.IsDead)await CreatureCmd.Damage(c,target,bonus,ValueProp.Unpowered,Me);
   }
  }
  await Offer(c);Refresh();await Sync(c);
 }
 public override decimal ModifyHpLostAfterOsty(Creature t,decimal n,ValueProp prop,Creature? from,CardModel? card,DamagePreviewTiming timing){
  if(t!=Me||n<Me.CurrentHp||s.saved||s.charge<9||!Has<Friend>())return n;
  if(timing==DamagePreviewTiming.None){s.saved=true;Charge(-9);}
  return 0;
 }
 public override async Task AfterDamageReceived(PlayerChoiceContext c,Creature t,DamageResult result,ValueProp prop,Creature? from,CardModel? card){
  if(t!=Me||!result.WasFullyBlocked||result.BlockedDamage<=0||from?.IsEnemy!=true||from.IsDead)return;
  int n=0;
  if(s.duel&&result.BlockedDamage>=8){s.duel=false;n=30;}
  if(s.counter>0){
   if(s.wrath>0)MagatsuRig.CueFor(Me,"Attack");
   s.counter--;n+=6+s.wrath+10*(s.cascade/4);
   if(s.cascade>0)await CreatureCmd.GainBlock(Me,s.cascade,ValueProp.Unpowered,null);
   Charge(s.wrathCharge);
   if(!s.firstCounter){
    s.firstCounter=true;s.tigerNext=s.tiger;
    if(Has<Hilt>())n+=6;
    if(s.eternity>0){s.eye+=s.eternity;s.energy+=s.nextEnergy;Refresh();}
    if(s.still>0)await CreatureCmd.GainBlock(Me,s.still,ValueProp.Unpowered,null);
   }
  }
  Refresh();await Sync(c);if(n>0)await CreatureCmd.Damage(c,from,n,ValueProp.Unpowered,Me);
 }
 internal async Task Run(PlayerChoiceContext c,CardPlay play,EiCard card){
  if(s.wrath>0)MagatsuRig.CueFor(Me,card.Type==CardType.Attack?"Attack":"Cast");
  var t=play.Target;bool u=card.IsUpgraded;
  int N(int a,int b)=>u?b:a;
  async Task Block(int n)=>await CreatureCmd.GainBlock(Me,n,ValueProp.Move,play);
  async Task Hit(int n,bool all=false){
   foreach(var foe in all?Battle.HittableEnemies.ToArray():new[]{t})
    if(foe!=null&&!foe.IsDead){if(card is MusouSlash)EiMotion.Strike(foe,all);await CreatureCmd.Damage(c,foe,n,ValueProp.Move,Me,card,play);}
  }
  async Task Draw(int n)=>await CardPileCmd.Draw(c,n,Owner);
  async Task<bool> StoreOne(){
   if(s.stored!=null||Owner.PlayerCombatState!.Hand.Cards.Count==0)return false;
   var pick=(await CardSelectCmd.FromHand(c,Owner,new CardSelectorPrefs(new MegaCrit.Sts2.Core.Localization.LocString("cards",card.Id.Entry+".selectionScreenPrompt"),0,1),x=>x is not MusouSlash&&!x.IsDupe,card)).FirstOrDefault();
   if(pick==null)return false;
   s.stored=Battle.CloneCard(pick);
   await CardPileCmd.RemoveFromCombat(pick);
   if(s.seasons>0){s.eye+=s.seasonEyes;Charge(s.seasons);}
   if(!s.bookmark&&Has<Bookmark>()&&Space){s.bookmark=true;await Copy(s.stored,false);}
   return true;
  }
  switch(card.Index){
   case 0:await Hit(N(6,9));break;
   case 1:await Block(N(5,8));break;
   case 2:await Block(N(5,8));s.eye+=N(3,4);await Draw(1);break;
   case 3:await Hit(N(12,16));Charge(N(2,3));break;
   case 4:
    if(!Ready)return;
    bool chain=CanChain;int count=s.charge;bool first=!s.used;s.used=true;s.slashes++;
    int strike=count==9?FullHit:5*count;
    if(count==9)s.storedDamage=0;
    Charge(-count);if(chain)Charge(2);
    if(first&&Refined)Charge(2);
    if(s.revolve>0&&!s.revolved){s.revolved=true;Charge(s.revolve);}
    if(s.afterglow>0){await Block(s.afterglow);s.eye+=s.glowEyes;}
    await Hit(strike,count==9);
    if(first){await PlayerCmd.GainEnergy(1,Owner);await Draw(1);}
    if(s.slashes<=2&&Has<TideGuard>())await Draw(1);
    if(count==9){
     await PlayerCmd.GainEnergy(1,Owner);await Draw(1);
     if(!s.meal&&Has<Milk>()){s.meal=true;await CreatureCmd.Heal(Me,3);}
     if(s.dream>0){await PlayerCmd.GainEnergy(s.dreams,Owner);await Draw(s.dream);}
    }break;
   case 5:await Block(N(7,10));Charge(2);await Draw(1);break;
   case 6:Charge(N(3,4));break;
   case 7:await Hit(N(11,15));if(s.before>=3)await Draw(1);break;
   case 8:await Hit(N(15,19));if(t?.IsDead==false)await PowerCmd.Apply<VulnerablePower>(c,t,2,Me,card);break;
   case 9:Charge(2);s.wheel+=N(3,4);break;
   case 10:int foes=Battle.HittableEnemies.Count;await Hit(N(17,23),true);Charge(foes*N(1,2));break;
   case 11:s.dreams++;s.dream+=N(2,3);break;
   case 12:Charge(9-s.charge);await CreatureCmd.Damage(c,Me,N(3,1),ValueProp.Unblockable|ValueProp.Unpowered,Me);if(!Me.IsDead)await Draw(2);break;
   case 13:await Hit(N(5,7));break;
   case 14:await Hit(N(10,14));break;
   case 15:int flowDraw=s.eye>=4?2:1;s.eye+=N(3,4);await Draw(flowDraw);break;
   case 16:await Hit(N(9,12),true);s.eye+=N(1,2);break;
   case 17:s.eye+=2;s.omen+=N(2,3);break;
   case 18:await Block(N(5,8));s.eye+=N(2,3);s.screen+=3;break;
   case 19:await Draw(N(3,4));s.eye+=Owner.PlayerCombatState!.Hand.Cards.Count(x=>x.Type==CardType.Attack);break;
   case 20:s.eye+=N(4,5);s.wide+=N(3,5);break;
   case 21:await Block(N(8,11));await StoreOne();break;
   case 22:await Hit(N(10,13));if(Battle.HittableEnemies.Count>0)await StoreOne();break;
   case 23:if(await StoreOne()){await Block(3);await Draw(N(1,2));}break;
   case 24:await Block(N(7,10)+(s.stored!=null?5:0));break;
   case 25:await Draw(N(2,3));if(await StoreOne())await PlayerCmd.GainEnergy(1,Owner);break;
   case 26:s.shadow+=N(5,8);s.shadowCharge=Math.Max(s.shadowCharge,N(2,3));break;
   case 27:await Hit(N(21,28));if(s.returned==card)await Hit(N(21,28));break;
   case 28:s.seed+=N(3,4);await StoreOne();break;
   case 29:await Block(N(8,11));s.counter++;break;
   case 30:bool attack=t?.Monster?.IntendsToAttack==true;await Hit(N(9,12));if(attack)s.counter++;else if(s.counter>0&&t?.IsDead==false){s.counter--;await Hit(6);}break;
   case 31:await Block(N(6,9));if(!Battle.HittableEnemies.Any(x=>x.Monster?.IntendsToAttack==true))s.energy++;break;
   case 32:await Block(N(15,19));s.counter+=3;break;
   case 33:await Block(N(16,21));s.duel=true;break;
   case 34:s.counter+=2;s.still+=N(4,7);break;
   case 35:foreach(var foe in Battle.HittableEnemies.ToArray())await PowerCmd.Apply<WeakPower>(c,foe,N(1,2),Me,card);s.counter+=3;await Draw(1);break;
   case 36:s.counter+=4;s.wrathCharge+=2;s.wrath+=N(9,13);break;
   case 37:await Hit(N(11,15));if(s.used){Charge(2);await Draw(1);}break;
   case 38:await Block(N(7,10));Charge(N(3,4));if(s.charge==9)await Draw(2);break;
   case 39:Charge(3);s.glowEyes++;s.afterglow+=N(6,9);break;
   case 40:s.eye+=N(1,2);await Hit(N(5,7));await Hit(N(5,7));break;
   case 41:await Block(N(6,9));s.eye+=3;if(s.triggers>0){s.armorHits+=2;await Draw(1);}break;
   case 42:int burst=(int)card.DynamicVars.CalculatedDamage.Calculate(null);s.eye-=SpareEyes;await Hit(burst,true);break;
   case 43:if(await StoreOne()){s.craneDraw=1;await Block(N(6,9));}break;
   case 44:await Block(N(7,10));await Draw(s.returned!=null?3:1);break;
   case 45:await Hit(N(25,33));if(s.returned!=null){await Hit(N(25,33));Charge(3);}break;
   case 46:await Block(N(4,6));s.counter++;break;
   case 47:await Hit(N(11,15)+Math.Min(6,s.counter)*5);break;
   case 48:s.counter+=4;s.nextEnergy++;s.eternity+=N(3,4);break;
   // Resolve and draw
   case 49:await Hit(N(4,6));if(s.charge<3)Charge(N(1,2));break;
   case 50:await Block(N(6,9));s.nextCharge+=N(3,4);break;
   case 51:await Hit(N(9,12));if(s.used){Charge(N(2,3));await Draw(1);};break;
   case 52:await Hit(N(13,17),true);
    if(s.charge>=6)foreach(var foe in Battle.HittableEnemies.ToArray())await PowerCmd.Apply<WeakPower>(c,foe,1,Me,card);
    break;
   case 53:if(s.charge<2)break;Charge(-2);await PlayerCmd.GainEnergy(1,Owner);await Draw(N(1,2));break;
   case 54:await Block(N(4,7));s.eye+=s.charge/N(3,2);await Draw(1);break;
   case 55:await Hit(N(22,30));if(s.charge>=3&&t?.IsDead==false)await PowerCmd.Apply<VulnerablePower>(c,t,2,Me,card);break;
   case 56:await Draw(1);s.revolve+=N(4,5);break;
   case 57:await Hit(N(28,36),true);for(int i=0;i<Math.Min(4,s.slashes);i++)await Hit(12,true);break;
   // Eye follow-ups
   case 58:await Hit(N(5,7));if(s.eye==0)s.eye+=N(1,2);break;
   case 59:await Hit(N(7,10));if(s.attacks>0)await Hit(5);break;
   case 60:await Block(N(8,11));if(Battle.HittableEnemies.Any(x=>x.Monster?.IntendsToAttack==true))s.eye+=N(2,3);break;
   case 61:bool hadEye=s.eye>0;await Hit(N(6,8),true);if(hadEye)await Hit(3,true);break;
   case 62:await Hit(N(12,16));if(s.triggers>=1){await PlayerCmd.GainEnergy(1,Owner);await Draw(1);}break;
   case 63:if(s.eye<2)break;s.eye-=2;await PlayerCmd.GainEnergy(1,Owner);await Draw(N(2,3));break;
   case 64:s.eye+=N(3,4);s.raven+=N(4,6);break;
   case 65:s.stars+=N(3,4);s.starEnergy++;break;
   case 66:s.eye+=5;s.iris+=N(4,6);break;
   // Stored cards
   case 67:if(await StoreOne())await Block(N(6,9));break;
   case 68:await Draw(1);await Block(N(6,9));if(s.stored!=null)await Draw(1);break;
   case 69:await Hit(N(8,11));if(s.stored!=null&&t?.IsDead==false)await PowerCmd.Apply<VulnerablePower>(c,t,1,Me,card);break;
   case 70:await Block(N(7,10));if(await StoreOne())s.counter++;break;
   case 71:await Draw(N(2,3));if(await StoreOne())s.energy+=2;break;
   case 72:await Hit(N(12,16));if(s.returned!=null){await Block(6);if(Battle.HittableEnemies.Count>0)await StoreOne();}break;
   case 73:await Hit(N(18,24),true);if(s.returned==card)foreach(var foe in Battle.HittableEnemies.ToArray()){await PowerCmd.Apply<WeakPower>(c,foe,2,Me,card);await PowerCmd.Apply<VulnerablePower>(c,foe,1,Me,card);}break;
   case 74:await Draw(2);s.seasons+=N(3,4);s.seasonEyes+=2;break;
   case 75:await Draw(1);s.butterfly+=N(6,9);s.butterflyDraw++;await StoreOne();break;
   // Counters
   case 76:await Block(N(7,10));s.counter+=Battle.HittableEnemies.Count(x=>x.Monster?.IntendsToAttack==true)>=2?3:1;break;
   case 77:await Block(N(9,12)+(s.counter>0?4:0));break;
   case 78:bool incoming=t?.Monster?.IntendsToAttack==true;await Hit(N(8,11));if(incoming&&t?.IsDead==false)await PowerCmd.Apply<WeakPower>(c,t,1,Me,card);break;
   case 79:await Block(N(14,18));s.counter+=Math.Min(4,Battle.HittableEnemies.Count);break;
   case 80:await Hit(N(11,15));if(s.counter>0){s.counter--;await Hit(14);}break;
   case 81:await Block(N(8,11));s.counter+=s.used?4:2;break;
   case 82:s.counter+=2;s.tiger+=N(8,12);break;
   case 83:await Block(N(22,28));s.counter+=4;s.cascade+=4;break;
   case 86:await Block(N(9,12));s.eye+=N(5,7);await Draw(2);break;
   case 87:await Block(N(14,18));s.counter+=3;if(s.used)Charge(N(2,3));break;
   case 85:await Hit(N(12,16));await Hit(N(12,16));Charge(N(3,4));await Draw(1);break;
   case 84:s.counter+=N(4,6);s.bastion+=N(4,6);break;
  }
  Refresh();await Sync(c);
 }
}


