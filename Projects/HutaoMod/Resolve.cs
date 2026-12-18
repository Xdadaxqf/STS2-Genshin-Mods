using MegaCrit.Sts2.Core.Localization;
namespace HutaoMod;
public abstract partial class HatBase {
 internal async Task Resolve(PlayerChoiceContext c,CardPlay p,PlumCard card){
  var id=card.No;bool u=card.IsUpgraded;int N(int a,int b)=>u?b:a;
  int pay=Life.Cost(id,Me);
  if(pay>0){
   var hp=Me.CurrentHp;if(hp<=pay)return;
   await CreatureCmd.Damage(c,Me,pay,ValueProp.Unblockable|ValueProp.Unpowered,Me);
   if(Me.IsDead||hp-Me.CurrentHp!=pay)return;
   await RefreshLife(c);await Check(c);await EarnVeil(c,pay);if(!beads&&Has<RedBeads>()){beads=true;await Draw(1);}if(!paid){paid=true;await Block(Power[18]);}
  }else if(id==24)return;
  bool low=Low,attack=card.Type==CardType.Attack,dance=attack&&Dance>0;
  if(dance){
   Dance--;
   if(!guardedDance&&Copies[23]>0){guardedDance=true;await Block(Copies[23]*3+Power[23]*2);}
  }
  if(attack&&!courage&&Power[19]>0){
   courage=true;await PowerCmd.Apply<FlexPotionPower>(c,Me,low?Power[19]:Copies[19],Me,card);
  }
  var t=p.Target!;var foes=Foes;var marked=foes.Where(Flowers.ContainsKey).ToHashSet();
  bool flower=marked.Contains(t),any=marked.Count>0;
  var hit=new HashSet<Creature>();bool killed=false;
  async Task Strike(Creature foe,int damage){
   if(foe==null||foe.IsDead||Me.IsDead)return;
   if(attack&&!emberSpent&&Life.Tier(Me)==2){emberSpent=true;damage+=Life.Bonus;}
   if(hit.Add(foe)&&dance&&low)damage+=4;
   await CreatureCmd.Damage(c,foe,damage,ValueProp.Move,Me,card,p);killed|=foe.IsDead;
  }
  Task Hit(int n)=>Strike(t,n);
  async Task All(int n){foreach(var x in foes)await Strike(x,n);}
  async Task Weak(Creature x,int n=1){if(!x.IsDead)await PowerCmd.Apply<WeakPower>(c,x,n,Me,card);}
  async Task Expose(int n=1){if(!t.IsDead)await PowerCmd.Apply<VulnerablePower>(c,t,n,Me,card);}
  async Task Draw(int n){if(n>0&&!Me.IsDead)await CardPileCmd.Draw(c,n,Owner);}
  Task Guard(int n)=>Block(n,p);
  var pc=Owner.PlayerCombatState!;
  CardSelectorPrefs Pref(int min,int max)=>new(new LocString("cards",card.Id.Entry+".selectionScreenPrompt"),min,max);
  async Task<CardModel[]> Hand(int min=0,int max=1,bool ghost=false){
   bool Filter(CardModel x)=>x!=card&&(!ghost||x is LittleGhost);
   if(!pc.Hand.Cards.Any(Filter))return [];
   return (await CardSelectCmd.FromHand(c,Owner,Pref(min,max),Filter,card)).ToArray();
  }
  async Task<CardModel[]> Choose(IEnumerable<CardModel> src,bool optional=false){
   var list=src.ToArray();if(list.Length==0)return [];
   if(!optional&&list.Length==1)return list;
   return (await CardSelectCmd.FromSimpleGrid(c,list,Owner,Pref(optional?0:1,optional?list.Length:1))).ToArray();
  }
  async Task DiscardOne(int min,int count){
   var pick=await Hand(min);if(pick.Length>0){await CardCmd.Discard(c,pick);await Draw(count);}
  }
  void AddDance(int n)=>Dance=Math.Min(3,Dance+n);
  if(card.Type==CardType.Power){
   Power[id]+=id switch{18=>N(5,8),19=>N(2,3),23 or 26 or 63 or 76=>N(1,2),36 or 65 or 82=>N(4,6),39=>N(12,17),43=>N(4,6),57=>N(3,5),46 or 86=>N(5,8),56=>1,_=>throw new InvalidOperationException()};
   Copies[id]++;if(id==82)await Guard(N(4,6));if(id==56&&u)upGhost++;await Badge(c,id,Copies[id],Me);return;
  }
  switch(id){
   case 1:await Hit(N(6,9));break;
   case 2:await Guard(N(5,8));break;
   case 3:PlumFx.Emit(Me,"dance");AddDance(N(2,3));break;
   case 4:case 87:await Hit(id==4?N(9,12):N(12,16));await Mark(c,t);if(id==87)AddDance(1);break;
   case 5:{
    bool limit=false;
    if(any&&Life.Heal(Me,Heals)>Life.Heal(Me,Heals,true)){
     var options=await CardSelectCmd.FromSimpleGrid(c,[card],Owner,Pref(0,1));
     limit=options.Any();
    }
    await All(N(13,17));
    if(any&&Heals>0&&!Me.IsDead){int n=Life.Heal(Me,Heals,limit);
    if(n>0){
     Heals-=n;
     var beforeHeal=Me.CurrentHp;
     await CreatureCmd.Heal(Me,n);
     int actual=Math.Clamp(Me.CurrentHp-beforeHeal,0,n);
     Heals+=n-actual;
     if(actual>0){await RefreshLife(c);PlumFx.Emit(Me,"heal");}
    }}}break;
   case 6:await Hit(N(4,6));break;
   case 7:await Hit(N(10,13)+(low?4:0));break;
   case 8:await Hit(N(13,17));break;
   case 9:await Hit(N(17,22));if(flower)await Hit(6);break;
   case 10:await Hit(N(4,5));await Hit(N(4,5));if(low)await Guard(N(3,5));break;
   case 11:await Guard(N(8,11));if(low)await Draw(1);break;
   case 12:await Guard(N(14,18));break;
   case 13:await Guard(N(3,5)+(paid?4:0));break;
   case 14:await Draw(N(2,3));if(low)await Guard(8);break;
   case 15:await Hit(N(8,11));if(dance)await Draw(1);break;
   case 16:await Draw(N(2,3));break;
   case 17:await Hit(N(20,25)+(paid?6:0));break;
   case 20:await Guard(N(8,11));if(paid)foreach(var x in foes)await Weak(x);break;
   case 21:{
    AddDance(N(1,2));var picks=await Choose(pc.DiscardPile.Cards.Where(x=>x.Type==CardType.Attack));
    if(picks.Length==0)await Draw(1);else await CardPileCmd.Add(picks[0],PileType.Hand);break;
   }
   case 22:await All(N(14,18));if(low)await All(5);break;
   case 24:await Guard(pay*2);await Draw(N(1,2));break;
   case 25:for(int i=0;i<(dance?4:3);i++)await Hit(N(9,11));if(dance)await Guard(N(8,11));break;
   case 27:await Hit(N(5,8));if(flower)await Hit(3);await Mark(c,t);break;
   case 28:await Guard(N(6,9));await Mark(c,t);break;
   case 29:await Guard(N(6,9)+(any?4:0));break;
   case 30:await Hit(N(8,11));if(flower)await Guard(5);break;
   case 31:await Mark(c,t);await Weak(t,N(1,2));break;
   case 32:await All(N(11,15));foreach(var x in foes)await Mark(c,x);break;
   case 33:await Draw(N(2,3));if(any)await Guard(5);break;
   case 34:await Hit(N(9,12));if(flower)await Expose();break;
   case 35:await Guard(N(8,11));if(flower)await Weak(t,N(1,2));break;
   case 37:await Hit(N(7,10));if(!flower)await Mark(c,t);await Detonate(c,t);await Bloom(c);break;
   case 38:foreach(var x in foes)await Mark(c,x);if(any)await Guard(N(6,10));break;
   case 40:if(flower){await Fire(c,t,N(6,10));if(t.IsDead)foreach(var x in Foes)await Mark(c,x);}break;
   case 41:await Hit(N(18,23));if(flower)foreach(var x in foes)if(x!=t)await Strike(x,N(10,14));break;
   case 42:await Guard(N(7,10));foreach(var x in foes)if(marked.Contains(x))await Mark(c,x);await Draw(1);break;
   case 44:foreach(var x in foes){await Mark(c,x);if(u)await Mark(c,x);}for(int i=0;i<N(2,3);i++)foreach(var x in foes)await Detonate(c,x);await Bloom(c);break;
   case 45:await All(N(13,17));foreach(var x in foes)if(marked.Contains(x))await Strike(x,9);else await Mark(c,x);break;
   case 47:await Hit(N(8,11));await Ghost(1,0);break;
   case 48:await Guard(N(7,10));await Ghost(1,0);break;
   case 49:await Ghost(2,N(1,2));break;
   case 50:await Ghost(1,N(0,1));await Draw(1);break;
   case 51:await Hit(N(9,12));if(exhausted>0)await Hit(5);break;
   case 52:case 53:
    if(id==52)await Guard(N(6,9));else await Hit(N(7,10));
    foreach(var x in await Hand())if(await CardCmd.Exhaust(c,x)!=null){if(id==52)await Guard(5);else await Draw(2);}break;
   case 54:await Guard(N(7,10)+(pc.Hand.Cards.Any(x=>x.Keywords.Contains(CardKeyword.Ethereal))?4:0));break;
   case 55:await All(N(7,10));if(ghostPlayed)foreach(var x in foes)await Weak(x);break;
   case 58:int made=0;foreach(var x in await Hand(0,2))if(await CardCmd.Exhaust(c,x)!=null)made++;await Ghost(made,u?made:0);await Draw(1+made);break;
   case 59:await All(N(14,18));await Ghost(2,0);break;
   case 60:await Guard(N(8,11));foreach(var x in await Hand(0,1,true)){if(x.IsUpgradable)CardCmd.Upgrade(x);await CardPileCmd.Add(x,PileType.Draw,CardPilePosition.Top);}break;
   case 61:await Hit(N(8,11));if(pc.Hand.Cards.Any(x=>x is LittleGhost))await Expose(2);break;
   case 62:foreach(var x in await Hand(1))if(await CardCmd.Exhaust(c,x)!=null){await Ghost(N(1,2),0);await Draw(1);}break;
   case 64:await Ghost(N(3,4),4);break;
   case 66:await Hit(N(17,21));for(int i=0;i<Math.Min(4,exhausted);i++)await Hit(4);break;
   case 67:await All(N(7,10));break;
   case 68:if(t.Block>0)await CreatureCmd.LoseBlock(c,t,t.Block,Me);await Hit(N(18,23));break;
   case 69:await Hit(N(6,9));await Weak(t);break;
   case 70:await Hit(N(8,10));var drop=await Choose(pc.DrawPile.Cards.Take(N(2,3)),true);if(drop.Length>0)await CardCmd.Discard(c,drop);break;
   case 71:await Guard(N(7,10));await DiscardOne(0,1);break;
   case 72:await Guard(N(17,22));break;
   case 73:await Draw(N(4,5));await DiscardOne(1,0);break;
   case 74:await DiscardOne(1,N(2,3));break;
   case 75:await Guard(N(8,11));foreach(var x in await Hand())CardCmd.ApplySingleTurnRetain(x);break;
   case 77:await PlayerCmd.GainEnergy(1,Owner);await Draw(N(1,2));break;
   case 78:foreach(var x in await Choose(pc.DrawPile.Cards.Where(x=>x.Type is CardType.Attack or CardType.Skill)))await CardPileCmd.Add(x,PileType.Hand);break;
   case 79:await Guard(N(15,19));foreach(var x in foes)await Weak(x);break;
   case 80:await Hit(N(7,10));if(t.IsDead)await Draw(2);else await Expose();break;
   case 81:await Guard(N(7,10));energy++;break;
   case 83:await Draw(N(3,4));discount++;break;
   case 84:await All(N(24,31));if(killed)await PlayerCmd.GainEnergy(1,Owner);break;
   case 85:await Guard(N(12,16));PlayerCmd.EndTurn(Owner,false);break;
   default:throw new InvalidOperationException("Missing card "+id);
  }
  if(dance)foreach(var x in foes)if(hit.Contains(x)&&!x.IsDead)await Mark(c,x);
  if(dance||id is 3 or 21 or 87)await Badge(c,0,Dance,Me);
 }
}



