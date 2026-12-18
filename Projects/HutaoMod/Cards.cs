global using MegaCrit.Sts2.Core.CardSelection;
global using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Entities.Powers;
namespace HutaoMod;

public abstract class PlumCard(int index,int cost,CardType type,CardRarity rarity,TargetType target):ModCardTemplate(cost,type,rarity,target,index!=6){
 public int No=>index;
 protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> AdditionalHoverTips=>PlumTerms.For(No);
 public override string CustomPortraitPath=>"res://HutaoMod/"+GetType().Name+".ctex";
 public override CardPoolModel Pool=>ModelDb.CardPool<PlumCards>();
 protected override HashSet<CardTag> CanonicalTags=>No switch{1=>[CardTag.Strike],2=>[CardTag.Defend],_=>base.CanonicalTags};
 public override IEnumerable<CardKeyword> CanonicalKeywords=>No switch{
  3=>[CardKeyword.Retain],6=>[CardKeyword.Ethereal,CardKeyword.Exhaust],85=>[CardKeyword.Retain,CardKeyword.Exhaust],
  5 or 13 or 16 or 24 or 31 or 40 or 42 or 44 or 50 or 58 or 62 or 64 or 77 or 78 or 83 or 84=>[CardKeyword.Exhaust],_=>[]};
 protected override bool IsPlayable=>!IsMutable||Owner==null||No switch{
  3 or 8 or 12 or 16 or 24=>Life.CanPay(No,Owner.Creature),
  40=>HatBase.Find(Owner)?.AnyFlower==true,
  62 or 74=>Owner.PlayerCombatState?.Hand.Cards.Any(x=>x!=this)==true,_=>true};
 protected override void OnUpgrade(){if(No==78)EnergyCost.UpgradeBy(-1);}
#if HU_TEST
 internal Task TryPlayTest(PlayerChoiceContext c,CardPlay p)=>OnPlay(c,p);
#endif
 protected override async Task OnPlay(PlayerChoiceContext c,CardPlay p){
  var hat=HatBase.Find(Owner);if(hat==null)return;
  if(No==40&&(p.Target==null||!hat.Flowers.ContainsKey(p.Target)))return;
  bool heavy=No is 9 or 17 or 22 or 25 or 32 or 41 or 45 or 59 or 66 or 68 or 84;
  var actor=Owner.Creature;
  string motion=No==5?"Cast":heavy?"Heavy":Type==CardType.Attack?"Attack":"Cast";
  if(No==5&&actor.CombatState!=null)
   foreach(var foe in actor.CombatState.HittableEnemies)PlumFx.Emit(actor,"spirit",foe);
  if(heavy&&MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(actor)!=null)SfxCmd.Play(Owner.Character.AttackSfx);
  await CreatureCmd.TriggerAnim(actor,motion,No==5?.41f:heavy?.27f:motion=="Attack"?.13f:.19f);
  if(motion is "Heavy" or "Attack"&&p.Target!=null)PlumFx.Emit(actor,heavy?"cleave":"cut",p.Target);
  await hat.Resolve(c,p,this);
 }
}
public abstract class PlumStatus(int key):ModPowerTemplate{
 public override PowerType Type=>key==1?PowerType.Debuff:PowerType.Buff;
 public override PowerStackType StackType=>PowerStackType.Counter;
 public override string CustomIconPath=>"res://HutaoMod/"+GetType().Name+".ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 public override Task AfterRemoved(Creature oldOwner){
  if(key==1&&oldOwner.CombatState is {} battle)foreach(var p in battle.Players)HatBase.Find(p)?.Flowers.Remove(oldOwner);
  return Task.CompletedTask;
 }
 internal void UpdateCount(int n){if(n!=Amount)SetAmount(n,true);}
}
[RegisterRelic(typeof(PlumRelics))]
[RegisterTouchOfOrobasRefinement(typeof(GoldenHat))]
public sealed class PlumHat:HatBase{}
[RegisterRelic(typeof(PlumRelics))] public sealed class GoldenHat:HatBase{}
public abstract partial class HatBase:ModRelicTemplate{
 public override RelicRarity Rarity=>this is GoldenHat?RelicRarity.Ancient:RelicRarity.Starter;
 public override string CustomIconPath=>this is GoldenHat?"res://HutaoMod/Refined.ctex":"res://HutaoMod/PlumHat.ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 public override string CustomIconOutlinePath=>CustomIconPath;
 internal static HatBase? Find(Player? p)=>p?.Relics.OfType<HatBase>().FirstOrDefault();
 internal Dictionary<Creature,int> Flowers=new();
 internal int Dance,Heals;
 internal int[] Power=new int[88],Copies=new int[88];
 int energy,discount,attacks,played,exhausted,ghosts,upGhost,seenTypes;
 bool guardedDance,used,paid,courage,petals,ghostPlayed,ledger;
 Creature Me=>Owner.Creature;
 bool Low=>Life.Tier(Me)>0;
 Creature[] Foes=>Me.CombatState?.HittableEnemies.ToArray()??[];
 internal bool AnyFlower=>Foes.Any(Flowers.ContainsKey);
 async Task Show<T>(PlayerChoiceContext c,int amount,Creature target) where T:PlumStatus{
  if(target.IsDead)return;
  var p=target.Powers.OfType<T>().FirstOrDefault();
  if(amount<=0){if(p!=null)await PowerCmd.Remove(p);return;}
  if(p==null){await PowerCmd.Apply<T>(c,target,amount,Me,null);p=target.Powers.OfType<T>().FirstOrDefault();}
  p?.UpdateCount(amount);
 }
 Task Mark(PlayerChoiceContext c,Creature t)=>SetFlower(c,t,Math.Min(8,Flowers.GetValueOrDefault(t)+2));
 async Task SetFlower(PlayerChoiceContext c,Creature t,int n){
  if(t.IsDead){Flowers.Remove(t);return;}
  bool fresh=n>0&&!Flowers.ContainsKey(t);if(n>0)Flowers[t]=n;else Flowers.Remove(t);
  int show=Me.CombatState!.Players.Select(p=>Find(p)?.Flowers.GetValueOrDefault(t)??0).Sum();
  await Badge(c,1,show,t);
  if(!t.Powers.OfType<Sign1>().Any())Flowers.Remove(t);else if(fresh)PlumFx.Emit(t,"mark");
 }
 public override Task AfterPowerAmountChanged(PlayerChoiceContext c,PowerModel power,decimal amount,Creature? applier,CardModel? source){
  if(power is Sign1&&power.Amount<=0&&power.Owner!=null)Flowers.Remove(power.Owner);return Task.CompletedTask;
 }
 async Task Block(int n,CardPlay? p=null){if(n>0&&!Me.IsDead)await CreatureCmd.GainBlock(Me,n,p==null?ValueProp.Unpowered:ValueProp.Move,p);}
 async Task Fire(PlayerChoiceContext c,Creature t,int n){if(n>0&&!t.IsDead&&!Me.IsDead)await CreatureCmd.Damage(c,t,n,ValueProp.Unpowered,Me);}
 async Task Detonate(PlayerChoiceContext c,Creature t){
  if(!Flowers.TryGetValue(t,out int n)||t.IsDead)return;
  PlumFx.Emit(t,"burn");await Fire(c,t,n*(Low?4:3)+Power[43]);if(t.IsDead||!Flowers.ContainsKey(t))return;
  await SetFlower(c,t,n/2);
  if(n==1){PlumFx.Emit(t,"fall");await Fire(c,t,Power[39]);if(!petals){petals=true;if(Has<SpringBell>())await Block(5);rebloom=Power[46]>0;}}
 }
 bool rebloom;
 async Task Bloom(PlayerChoiceContext c){
  if(!rebloom)return;rebloom=false;await Block(Power[46]);foreach(var t in Foes)await Mark(c,t);
 }
 async Task Ghost(int n,int upgraded){
  for(int k=0;k<n&&Me.CombatState!=null&&!Me.IsDead;k++){
   var g=Me.CombatState.CreateCard<LittleGhost>(Owner);if(k<upgraded)CardCmd.Upgrade(g);
   await CardPileCmd.AddGeneratedCardToCombat(g,Owner.PlayerCombatState!.Hand.Cards.Count>=CardPile.MaxCardsInHand?PileType.Discard:PileType.Hand,Owner);
  }
 }
 void ResetTurn(){
  attacks=played=exhausted=ghosts=seenTypes=discount=0;
  emberSpent=guardedDance=paid=courage=petals=ghostPlayed=ledger=rebloom=false;
 }
 public override Task BeforeCombatStart(){
  Flowers=new();Power=new int[88];Copies=new int[88];energy=Dance=upGhost=0;Heals=6;used=false;ResetVeil();ResetKeepsakes();ResetTurn();return Task.CompletedTask;
 }
 public override Task AfterCombatEnd(MegaCrit.Sts2.Core.Rooms.CombatRoom room)=>BeforeCombatStart();
 async Task Check(PlayerChoiceContext c){if(!used&&!Me.IsDead&&Low){used=true;await Block(this is GoldenHat?12:8);await EarnVeil(c,0);}}
 public override async Task AfterDamageReceived(PlayerChoiceContext c,Creature t,DamageResult result,ValueProp prop,Creature? from,CardModel? card){if(t==Me){if(watching&&from?.Side==CombatSide.Enemy&&result.UnblockedDamage>0)broken=true;await RefreshLife(c);await Check(c);}}
 public override async Task AfterPlayerTurnStart(PlayerChoiceContext c,Player p){
  if(p!=Owner)return;
  ResetTurn();await StartVeil(c);await RefreshLife(c);await Check(c);await OpenTurn(c);await OfferVeil();
  if(Low)Dance=Math.Min(3,Dance+Power[23]+(this is GoldenHat?1:0));
  if(energy>0){int gain=energy;energy=0;await PlayerCmd.GainEnergy(gain,Owner);}
  await Block(Power[82]);await Ghost(Copies[56],upGhost);await Badge(c,0,Dance,Me);
 }
 public override async Task BeforeSideTurnEnd(PlayerChoiceContext c,CombatSide side,IEnumerable<Creature> participants){
  if(side!=Me.Side||Me.IsDead||!participants.Contains(Me))return;
  if(Dance>0&&!pin&&Has<WhitePin>())pin=carryDance=true;Dance=discount=0;await Badge(c,0,0,Me);
  if(attacks>=(Low?2:3)&&Power[26]>0)await PowerCmd.Apply<StrengthPower>(c,Me,Power[26],Me,null);
  var list=Foes.Where(Flowers.ContainsKey).ToArray();
  if(list.Length>0)await Block(Power[36]);
  foreach(var t in list)await Detonate(c,t);
  await Bloom(c);
 }
 public override async Task AfterDeath(PlayerChoiceContext c,Creature t,CardModel? src,bool prevented,float length){
  if(prevented)return;
  if(t==Me&&Me.CombatState!=null){foreach(var f in Flowers.Keys.ToArray())await SetFlower(c,f,0);}
  else Flowers.Remove(t);
 }
 public override async Task AfterCardExhausted(PlayerChoiceContext c,CardModel card,bool ethereal){
  if(card.Owner!=Owner||Me.IsDead||Me.CombatState==null)return;
  if(++exhausted==1&&Power[63]>0)await PowerCmd.Apply<StrengthPower>(c,Me,Power[63],Me,null);
  if(card is not LittleGhost)return;
  if(ethereal&&!purse&&Has<LaughingPurse>())purse=carryDraw=true; if(ethereal){await Block(card.IsUpgraded?6:4);if(Power[65]>0)foreach(var t in Foes)await Fire(c,t,Power[65]);}
  if(++ghosts<=2&&Power[57]>0&&Foes.OrderBy(t=>t.CurrentHp).FirstOrDefault() is {} foe)await Fire(c,foe,Power[57]);
 }
 public override bool TryModifyEnergyCostInCombat(CardModel card,decimal originalCost,out decimal modifiedCost){
  bool ok=discount>0&&card.Owner==Owner&&card.Type==CardType.Attack&&originalCost>0&&!card.EnergyCost.CostsX;
  modifiedCost=ok?Math.Max(0,originalCost-discount):originalCost;return ok;
 }
 public override Task BeforeCardPlayed(CardPlay p){
  if(p.Card.Owner==Owner&&p.Card.Type==CardType.Attack&&!p.IsAutoPlay&&discount>0&&p.Card.EnergyCost.GetWithModifiers(CostModifiers.Local)>0)discount=0;
  return Task.CompletedTask;
 }
 public override async Task AfterCardPlayed(PlayerChoiceContext c,CardPlay p){
  if(p.Card.Owner!=Owner||Me.IsDead||Me.CombatState==null)return;
  await RecordPlay(c,p);await OfferVeil();if(p.Card.Type==CardType.Attack){attacks++;seenTypes|=1;}
  if(p.Card.Type==CardType.Skill)seenTypes|=2;
  if(p.Card is LittleGhost)ghostPlayed=true;
  played++;
  if(!ledger&&p.Resources.EnergySpent>=2){ledger=true;if(Power[76]>0)await CardPileCmd.Draw(c,Power[76],Owner);}
  if(played==3&&seenTypes==3&&Power[86]>0){
   int current=p.Card is HT086?1:0;
   await Block(Power[86]-(current==1?(p.Card.IsUpgraded?8:5):0));
   if(Copies[86]>current)await CardPileCmd.Draw(c,Copies[86]-current,Owner);
  }
 }
}





