using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
namespace RaidenMod;
public abstract class StormStatus(int key):ModPowerTemplate {
 internal int Key=>key;
 public override PowerType Type=>PowerType.Buff;
 public override PowerStackType StackType=>key==87?PowerStackType.Single:PowerStackType.Counter;
 CardModel? Stored=>key==87&&IsMutable?EngineRelic.Find(Owner?.Player)?.StoredCard:null;
 public override LocString Title{
  get{
   if(Stored is not {} card)return base.Title;
   var title=new LocString("cards","RAIDEN_MOD_STORED_CARD.displayName");
   title.Add("StoredName",card.Title);
   return title;
  }
 }
 protected override IEnumerable<IHoverTip> AdditionalHoverTips=>
  Stored is {} card?[HoverTipFactory.FromCard(card)]:base.AdditionalHoverTips;
 public override string CustomIconPath=>"res://RaidenMod/"+GetType().Name+".ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 
 protected override IEnumerable<DynamicVar> CanonicalVars=>key==11?[new DynamicVar("Bonus",0m),new DynamicVar("Rate",12m),new DynamicVar("Cap",144m),new DynamicVar("DrawCount",2m)]:key is 0 or 1 or 2 or 36 or 39 or 48 or 11 or 26 or 65 or 74 or 75 or 83?[new DynamicVar("Bonus",1m)]:base.CanonicalVars;
 internal void Show(int n,int bonus,int draw){
  if(key==11){DynamicVars["Rate"].BaseValue=12*n;DynamicVars["Cap"].BaseValue=144*n;DynamicVars["DrawCount"].BaseValue=draw;}
  if(key is 0 or 1 or 2 or 36 or 39 or 48 or 11 or 26 or 65 or 74 or 75 or 83)DynamicVars["Bonus"].BaseValue=bonus;if(n>0&&n!=Amount)SetAmount(n,true);}
}
public abstract partial class EngineRelic {
 int Bonus(int key)=>key switch{1=>6+s.iris,2=>6+s.wrath+10*(s.cascade/4)+(!s.firstCounter&&Has<Hilt>()?6:0),36=>s.wrathCharge,39=>s.glowEyes,48=>s.nextEnergy,0=>FullHit,11=>s.storedDamage,26=>s.shadowCharge,65=>s.starEnergy,74=>s.seasonEyes,75=>s.butterflyDraw,83=>10*(s.cascade/4),_=>1};
 void UpdateVisible(){foreach(var badge in Me.Powers.OfType<StormStatus>())badge.Show(Level(badge.Key),Bonus(badge.Key),s.dream);}
 async Task SyncBadge<T>(PlayerChoiceContext c,int key) where T:StormStatus {
  var n=Level(key);
  var badge=Me.Powers.OfType<T>().FirstOrDefault();
  if(n<=0){if(badge!=null)await PowerCmd.Remove(badge);return;}
  if(badge==null){
   await PowerCmd.Apply<T>(c,Me,n,Me,null);
   badge=Me.Powers.OfType<T>().FirstOrDefault();
  }
  badge?.Show(n,Bonus(key),s.dream);
 }
}


