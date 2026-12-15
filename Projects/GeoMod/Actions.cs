namespace GeoMod;
public abstract partial class HeartLogic {
 public async Task Run(PlayerChoiceContext c,Creature? target,CardModel? card,CardPlay? play,string script,bool plus,bool spear){
  var ops=new Dictionary<string,int>();
  foreach(string token in script.Split(' ')){
   int k=token.IndexOfAny("0123456789".ToCharArray());
   if(k<0)continue;
   var vals=token[k..].Split('/');
   ops[token[..k]]=int.Parse(plus?vals[^1]:vals[0]);
  }
  async Task Strike(decimal amount,bool all=false,bool fallen=false){
   int hits=ops.GetValueOrDefault("times",1)*(spear?Royal*(1+s.Echo):1);
   decimal bonus=(spear?s.Stance:0)+(s.Wealth>0?Owner.Gold/s.Wealth:0);
   for(int i=0;i<hits&&Me.CombatState!=null&&!Me.IsDead;i++){
    Creature[] enemies=all?Battle.HittableEnemies.ToArray():target is {IsDead:false}?[target]:[];
    if(enemies.Length==0)break;
    foreach(var enemy in enemies){
     if(enemy.IsDead)continue;
     var damage=(amount+bonus)*(fallen&&s.Frozen.Contains(enemy)?3:1)*(spear?1:Geo);
     await CreatureCmd.Damage(c,enemy,Math.Clamp(decimal.Floor(damage),0,100000000),ValueProp.Move,Me,card,play);
    }
   }
  }
  async Task Freeze(Creature? t){
   if(t is {IsDead:false,IsEnemy:true}&&s.Frozen.Add(t))await CreatureCmd.Stun(t);
  }
  foreach(var (op,n) in ops){
   if(Me.IsDead||Me.CombatState==null||Battle.HittableEnemies.Count==0)break;
   switch(op){
    case "choose":
     var rise=Battle.CreateCard<Rise>(Owner);
     var ward=Battle.CreateCard<Ward>(Owner);
     if(plus){rise.UpgradeInternal();ward.UpgradeInternal();}
     var pick=await CardSelectCmd.FromChooseACardScreen(c,[rise,ward],Owner,false);
     if(pick is Rise){Fx("pillar");await Strike(plus?15:10);Place(1);}
     else{Fx("jade");Shield(plus?18:12);await Pulse(c,1);}
     break;
    case "meteor":
     if(!Ready)return;
     Charge(-s.Cost);Fx("meteor",Battle.HittableEnemies.FirstOrDefault());
     await Strike((n+s.StarBonus)*Royal*(s.Flare?2:1)*(Has<Sun>()?2:1),true);
     s.StarBonus+=s.Climb;
     if(Me.CombatState!=null)foreach(var enemy in Battle.HittableEnemies.ToArray())await Freeze(enemy);
     await Pulse(c,1,s.Cost-1);break;
    case "hit":await Strike(n);break;
    case "times":break;
    case "aoe":await Strike(n,true);break;
    case "block":await CreatureCmd.GainBlock(Me,n,ValueProp.Move,play);break;
    case "draw":await CardPileCmd.Draw(c,n,Owner);break;
    case "pillar":Fx("pillar");Place(n);break;
    case "pulse":await Pulse(c,n);break;
    case "charge":Charge(n);break;
    case "collapse":var qty=s.Pillars;s.Pillars=0;if(qty>0)await Strike(qty*n,true);break;
    case "per":if(s.Pillars>0)await Strike(s.Pillars*n);break;
    case "base":s.Base+=n;break;
    case "grow":s.Growth+=n;break;
    case "auto":s.Auto+=n;break;
    case "cap":s.Cap+=n;break;
    case "jade":Fx("jade");Shield(n);break;
    case "bash":await Strike(s.Jade*n/100);break;
    case "shatter":var shield=s.Jade;s.Jade=0;await Strike(shield*n/100);break;
    case "double":s.Jade=Math.Min(int.MaxValue,2*s.Jade);break;
    case "energy":await PlayerCmd.GainEnergy(n,Owner);break;
    case "armor":s.Armor+=n;break;
    case "thorn":s.Thorn+=n;break;
    case "compound":s.Compound+=n;break;
    case "wave":await Strike(s.Jade*n/100,true);break;
    case "bonus":s.Bonus+=n;break;
    case "fallen":await Strike(n,true,true);break;
    case "gather":Charge(s.Pillars);break;
    case "stun":await Freeze(target);break;
    case "cost":s.Cost=Math.Min(n,s.Cost);break;
    case "flare":s.Flare=true;break;
    case "climb":s.Climb+=n;break;
    case "income":s.Income+=n;break;
    case "stance":s.Stance+=n;break;
    case "poise":s.Poise+=n;break;
    case "echo":s.Echo+=n;break;
    case "steady":s.Steady=true;break;
    case "chain":s.Chain+=n;break;
    case "pact":s.Deals.Add(n);break;
    case "gold":await PlayerCmd.GainGold(n,Owner);break;
    case "debt":s.Debt+=n;break;
    case "punish":if(s.Done>0)await Strike(s.Done*n);break;
    case "wealth":s.Wealth=n;break;
    case "patron":s.Patron=true;break;
    case "convert":int gold=Owner.Gold;await PlayerCmd.LoseGold(gold,Owner);Shield(gold);break;
    case "crown":Fx("crown");s.Crown=true;break;
    case "gift":s.Gift+=n;break;
    case "pardon":s.Pardon=true;break;
    case "boost":s.Boost=true;break;
    default:throw new InvalidOperationException(op);
   }
  }
  if(spear)s.Stance+=s.Chain;
  if(card==null)await Offer();
  Refresh();
 }
}



