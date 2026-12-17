global using MegaCrit.Sts2.Core.CardSelection;
global using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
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
 protected override bool IsPlayable=>index switch{4=>Owner?.GetRelic<Musou>()?.Ready==true,53=>Owner?.GetRelic<Musou>()?.DisplayAmount>=3,63=>Owner?.GetRelic<Musou>()?.Eyes>=2,_=>true};
 protected override void OnUpgrade(){}
 internal Task Execute(PlayerChoiceContext c,CardPlay p)=>OnPlay(c,p);
 protected override async Task OnPlay(PlayerChoiceContext c,CardPlay p){
  if(Owner.GetRelic<Musou>() is {} m)await m.Run(c,p,this);
 }
}
public abstract class EiRelic(RelicRarity rarity):ModRelicTemplate{
 public override RelicRarity Rarity=>rarity;
 public override string CustomIconPath=>"res://RaidenMod/"+GetType().Name+".ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 public override string CustomIconOutlinePath=>CustomIconPath;
}
public abstract partial class EngineRelic():EiRelic(RelicRarity.Starter){
 sealed class State{
  public int nextCharge,revolve,attacks,raven,stars,iris,seasons,seasonEyes,butterfly,butterflyDraw,starEnergy,tiger,cascade,bastion;
  public bool fullSlash;
  public int charge,eye,counter,wheel,dream,omen,screen,wide,shadow,seed,still,wrath,energy,triggers,before,afterglow,eternity;
  public bool used,meal,saved,bookmark,firstCounter,duel,paid,pending,busy;
  public CardModel? stored,returned;
 }
 State s=new();
 Creature Me=>Owner.Creature;
 ICombatState Battle=>Me.CombatState!;
 bool Has<T>() where T:RelicModel=>Owner.GetRelic<T>()!=null;
 public bool Ready=>!s.used&&s.charge>=(Has<Shell>()?9:3);
 public override bool ShowCounter=>true;
 public override int DisplayAmount=>s.charge;
 internal int Eyes=>s.eye;
 internal int Counters=>s.counter;
 void Refresh(){
  UpdateVisible();InvokeDisplayAmountChanged();
  var root=MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(Me)?.Visuals;
  if(root!=null)Narukami.ShowRing(root,s.charge,s.eye,s.counter,s.stored?.Title??"");
 }
 void Charge(int n){s.charge=Math.Clamp(s.charge+n,0,9);Refresh();}
 public override Task BeforeCombatStart(){s=new(){eye=Has<Grass>()?2:0};Refresh();return Task.CompletedTask;}
 public override Task AfterCombatEnd(CombatRoom room){s=new();InvokeDisplayAmountChanged();return Task.CompletedTask;}
 public override decimal ModifyMaxEnergy(Player player,decimal amount)=>player==Owner&&Has<Shell>()?amount+1:amount;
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
    if(s.butterfly>0){s.counter+=s.butterfly;await CardPileCmd.Draw(c,s.butterflyDraw,Owner);}
    if(s.shadow>0)await CreatureCmd.GainBlock(Me,s.shadow,ValueProp.Unpowered,null);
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
  s.fullSlash=false;s.attacks=s.cascade=s.screen=s.triggers=0;s.returned=null;
  
  if(s.counter>0&&s.bastion>0)await CreatureCmd.GainBlock(Me,3*Math.Min(s.counter,s.bastion),ValueProp.Unpowered,null);
  if(s.nextCharge>0){Charge(s.nextCharge);s.nextCharge=0;}
  s.eye+=s.omen;s.pending=s.stored!=null;
  if(s.energy>0){await PlayerCmd.GainEnergy(s.energy,p);s.energy=0;}
  await Offer(c);Refresh();await Sync(c);
 }
 public override async Task AfterCardPlayed(PlayerChoiceContext c,CardPlay play){
  if(play.Card.Owner!=Owner||Me.CombatState==null||Battle.HittableEnemies.Count==0)return;
  if(play.Card.Type==CardType.Attack)s.attacks++;
  if(play.Card.Type==CardType.Attack&&s.eye>0){
   s.eye--;s.triggers++;
   var foes=Battle.HittableEnemies.ToArray();
   var target=play.Target!=null&&foes.Contains(play.Target)?play.Target:Owner.RunState.Rng.CombatTargets.NextItem(foes);
   foreach(var foe in s.triggers<=s.wide?foes:[target!])
    if(foe!=null&&!foe.IsDead){EiMotion.Strike(foe,false,true);await CreatureCmd.Damage(c,foe,4+s.iris,ValueProp.Unpowered,Me);}
   if(s.triggers==1&&s.raven>0)await CreatureCmd.GainBlock(Me,s.raven,ValueProp.Unpowered,null);
   if(s.triggers%3==0&&s.stars>0){Charge(s.stars);await PlayerCmd.GainEnergy(s.starEnergy,Owner);}
   if(s.screen>0)await CreatureCmd.GainBlock(Me,s.screen,ValueProp.Unpowered,null);
   if(play.Card is Swift||s.triggers==3&&Has<Feather>())await CardPileCmd.Draw(c,(play.Card is Swift?1:0)+(s.triggers==3&&Has<Feather>()?1:0),Owner);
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
  if(s.duel&&result.BlockedDamage>=12){s.duel=false;n=15;}
  if(s.counter>0){
   s.counter--;n+=6+s.wrath;s.eye+=s.tiger;
   if(s.cascade>0)await CreatureCmd.GainBlock(Me,s.cascade,ValueProp.Unpowered,null);
   Charge(s.wrath>0?1:0);
   if(!s.firstCounter){
    s.firstCounter=true;
    if(Has<Hilt>())n+=6;
    if(s.eternity>0){s.eye+=s.eternity;s.energy++;Refresh();}
    if(s.still>0)await CreatureCmd.GainBlock(Me,s.still,ValueProp.Unpowered,null);
   }
  }
  await Sync(c);if(n>0)await CreatureCmd.Damage(c,from,n,ValueProp.Unpowered,Me);
 }
 internal async Task Run(PlayerChoiceContext c,CardPlay play,EiCard card){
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
   case 2:await Block(N(5,8));s.eye+=2;break;
   case 3:await Hit(N(8,11));Charge(1);break;
   case 4:
    if(!Ready)return;
    int count=s.charge;s.used=true;s.fullSlash=count==9;Charge(-9);
    if(s.revolve>0)Charge(s.revolve);
    if(s.afterglow>0){await Block(s.afterglow);s.eye++;}
    await Hit(count==9?36:3*count,count==9);
    if(count==9){
     await PlayerCmd.GainEnergy(1,Owner);await Draw(1);
     if(!s.meal&&Has<Milk>()){s.meal=true;await CreatureCmd.Heal(Me,3);}
     if(s.dream>0){await PlayerCmd.GainEnergy(1,Owner);await Draw(s.dream);}
    }break;
   case 5:await Block(N(6,9));Charge(2);break;
   case 6:Charge(N(2,3));break;
   case 7:await Hit(N(7,10));if(s.before>=5)await Draw(1);break;
   case 8:await Hit(N(13,17));if(t?.IsDead==false)await PowerCmd.Apply<VulnerablePower>(c,t,2,Me,card);break;
   case 9:s.wheel+=N(2,3);break;
   case 10:int foes=Battle.HittableEnemies.Count;await Hit(N(10,14),true);Charge(foes);break;
   case 11:s.dream+=N(2,3);break;
   case 12:Charge(9);await CreatureCmd.Damage(c,Me,N(3,1),ValueProp.Unblockable|ValueProp.Unpowered,Me);break;
   case 13:await Hit(N(4,6));break;
   case 14:await Hit(N(7,10));break;
   case 15:s.eye+=N(3,4);await Draw(1);break;
   case 16:await Hit(N(5,8),true);s.eye++;break;
   case 17:s.omen+=N(1,2);break;
   case 18:await Block(N(5,8));s.screen+=3;break;
   case 19:await Draw(N(2,3));s.eye+=Owner.PlayerCombatState!.Hand.Cards.Count(x=>x.Type==CardType.Attack);break;
   case 20:s.eye+=2;s.wide+=N(2,3);break;
   case 21:await Block(N(7,10));await StoreOne();break;
   case 22:await Hit(N(9,12));if(Battle.HittableEnemies.Count>0)await StoreOne();break;
   case 23:if(await StoreOne())await Draw(N(1,2));break;
   case 24:await Block(N(6,9)+(s.stored!=null?5:0));break;
   case 25:await Draw(N(2,3));await StoreOne();break;
   case 26:s.shadow+=N(5,8);break;
   case 27:await Hit(N(14,18));if(s.returned==card)await Hit(N(14,18));break;
   case 28:s.seed+=N(2,3);break;
   case 29:await Block(N(7,10));s.counter++;break;
   case 30:bool attack=t?.Monster?.IntendsToAttack==true;await Hit(N(8,11));if(attack)s.counter++;break;
   case 31:await Block(N(5,8));if(!Battle.HittableEnemies.Any(x=>x.Monster?.IntendsToAttack==true))s.energy++;break;
   case 32:await Block(N(13,17));s.counter+=3;break;
   case 33:await Block(N(16,21));s.duel=true;break;
   case 34:s.still+=N(4,7);break;
   case 35:foreach(var foe in Battle.HittableEnemies.ToArray())await PowerCmd.Apply<WeakPower>(c,foe,N(1,2),Me,card);s.counter+=2;break;
   case 36:s.counter+=3;s.wrath+=N(4,6);break;
   case 37:await Hit(N(7,10));if(s.used)Charge(2);break;
   case 38:await Block(N(7,10));if(s.charge==9)await Draw(2);else Charge(2);break;
   case 39:s.afterglow+=N(6,9);break;
   case 40:s.eye++;await Hit(N(4,6));await Hit(N(4,6));break;
   case 41:await Block(N(6,9));s.eye+=2;if(s.triggers>0)s.counter+=2;break;
   case 42:await Hit(N(10,14)+N(4,5)*s.triggers,true);break;
   case 43:s.eye+=N(1,2);if(await StoreOne())Charge(2);break;
   case 44:await Block(N(7,10));if(s.returned!=null)await Draw(2);break;
   case 45:await Hit(N(19,25));if(s.returned!=null){await Hit(10);Charge(3);}break;
   case 46:await Block(N(3,5));s.counter++;break;
   case 47:await Hit(N(8,11)+Math.Min(4,s.counter)*3);break;
   case 48:s.counter+=2;s.eternity+=N(2,3);break;
   // Resolve and draw
   case 49:await Hit(N(3,5));if(s.charge<3)Charge(1);break;
   case 50:await Block(N(5,8));s.nextCharge+=3;break;
   case 51:await Hit(N(8,11));if(s.used){Charge(2);await Draw(1);};break;
   case 52:await Hit(N(11,15),true);
    if(s.charge>=6)foreach(var foe in Battle.HittableEnemies.ToArray())await PowerCmd.Apply<WeakPower>(c,foe,1,Me,card);
    break;
   case 53:if(s.charge<3)break;Charge(-3);await PlayerCmd.GainEnergy(1,Owner);await Draw(N(1,2));break;
   case 54:await Block(N(4,7));s.eye+=s.charge/3;break;
   case 55:await Hit(N(15,20));if(s.charge>=3){Charge(-3);if(t?.IsDead==false)await PowerCmd.Apply<VulnerablePower>(c,t,2,Me,card);}break;
   case 56:s.revolve+=N(3,4);break;
   case 57:await Hit(N(22,28),true);if(s.used)await Hit(12,true);break;
   // Eye follow-ups
   case 58:await Hit(N(4,6));if(s.eye==0)s.eye++;break;
   case 59:await Hit(N(6,9));if(s.attacks>0)await Hit(5);break;
   case 60:await Block(N(7,10));if(Battle.HittableEnemies.Any(x=>x.Monster?.IntendsToAttack==true))s.eye+=2;break;
   case 61:bool hadEye=s.eye>0;await Hit(N(5,7),true);if(hadEye)await Hit(3,true);break;
   case 62:await Hit(N(9,12));if(s.triggers>=2){await PlayerCmd.GainEnergy(1,Owner);await Draw(1);}break;
   case 63:if(s.eye<2)break;s.eye-=2;await Draw(N(2,3));break;
   case 64:s.raven+=N(4,6);break;
   case 65:s.stars+=N(2,3);s.starEnergy++;break;
   case 66:s.eye+=3;s.iris+=N(2,3);break;
   // Stored cards
   case 67:if(await StoreOne())await Block(N(5,8));break;
   case 68:await Draw(1);await Block(N(5,8));if(s.stored!=null)await Draw(1);break;
   case 69:await Hit(N(7,10));if(s.stored!=null&&t?.IsDead==false)await PowerCmd.Apply<VulnerablePower>(c,t,1,Me,card);break;
   case 70:await Block(N(6,9));if(await StoreOne())s.counter++;break;
   case 71:await Draw(N(1,2));if(await StoreOne())s.energy++;break;
   case 72:await Hit(N(9,12));if(s.returned!=null){await Block(6);s.eye++;}break;
   case 73:await Hit(N(12,16),true);
    if(s.returned==card)foreach(var foe in Battle.HittableEnemies.ToArray())await PowerCmd.Apply<WeakPower>(c,foe,2,Me,card);
    break;
   case 74:await Draw(1);s.seasons+=N(2,3);s.seasonEyes++;break;
   case 75:await Draw(1);s.butterfly+=N(1,2);s.butterflyDraw++;break;
   // Counters
   case 76:await Block(N(6,9));s.counter+=Battle.HittableEnemies.Count(x=>x.Monster?.IntendsToAttack==true)>=2?3:1;break;
   case 77:await Block(N(8,11)+(s.counter>0?4:0));break;
   case 78:bool incoming=t?.Monster?.IntendsToAttack==true;await Hit(N(7,10));if(incoming&&t?.IsDead==false)await PowerCmd.Apply<WeakPower>(c,t,1,Me,card);break;
   case 79:await Block(N(12,16));s.counter+=Math.Min(4,Battle.HittableEnemies.Count);break;
   case 80:await Hit(N(8,12));if(s.counter>0){s.counter--;await Hit(8);}break;
   case 81:await Block(N(8,11));s.counter+=s.used?3:1;break;
   case 82:s.tiger+=N(1,2);break;
   case 83:await Block(N(22,28));s.counter+=4;s.cascade+=4;break;
   case 84:s.counter+=N(2,3);s.bastion+=N(4,6);break;
  }
  Refresh();await Sync(c);
 }
}


