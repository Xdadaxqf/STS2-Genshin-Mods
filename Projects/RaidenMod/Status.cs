using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
namespace RaidenMod;
public abstract class StormStatus(int key):ModPowerTemplate {
 internal int Key=>key;
 public override PowerType Type=>PowerType.Buff;
 public override PowerStackType StackType=>PowerStackType.Counter;
 public override string CustomIconPath=>"res://RaidenMod/"+GetType().Name+".ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 
 protected override IEnumerable<DynamicVar> CanonicalVars=>key is 0 or 11 or 26 or 65 or 74 or 75 or 83?[new DynamicVar("Bonus",1m)]:base.CanonicalVars;
 internal void Show(int n,int bonus){
  if(key is 0 or 11 or 26 or 65 or 74 or 75 or 83)DynamicVars["Bonus"].BaseValue=bonus;if(n>0&&n!=Amount)SetAmount(n,true);}
}
public abstract partial class EngineRelic {
 int Bonus(int key)=>key switch{0=>FullHit,11=>s.storedDamage,26=>s.shadowCharge,65=>s.starEnergy,74=>s.seasonEyes,75=>s.butterflyDraw,83=>10*(s.cascade/4),_=>1};
 void UpdateVisible(){foreach(var badge in Me.Powers.OfType<StormStatus>())badge.Show(Level(badge.Key),Bonus(badge.Key));}
 async Task SyncBadge<T>(PlayerChoiceContext c,int key) where T:StormStatus {
  var n=Level(key);
  var badge=Me.Powers.OfType<T>().FirstOrDefault();
  if(n<=0){if(badge!=null)await PowerCmd.Remove(badge);return;}
  if(badge==null){
   await PowerCmd.Apply<T>(c,Me,n,Me,null);
   badge=Me.Powers.OfType<T>().FirstOrDefault();
  }
  badge?.Show(n,Bonus(key));
 }
}
