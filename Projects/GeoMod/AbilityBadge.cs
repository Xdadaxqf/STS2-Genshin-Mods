using MegaCrit.Sts2.Core.Entities.Powers;
namespace GeoMod;
public abstract class AbilityBadge(string track):ModPowerTemplate {
 public override PowerType Type=>PowerType.Buff;
 public override PowerStackType StackType=>track==""?PowerStackType.Single:PowerStackType.Counter;
 public override string CustomIconPath=>"res://GeoMod/"+GetType().Name+".ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 int total;
 public override int DisplayAmount=>total;
 internal void Advance(string kind,decimal delta){
  if(track!=kind)return;
  total=(int)Math.Min(int.MaxValue,total+delta);
  InvokeDisplayAmountChanged();
 }
}
public abstract partial class HeartLogic {
 async Task AddBadge<T>(PlayerChoiceContext c,CardModel card) where T:AbilityBadge {
  if(!Me.HasPower<T>())await PowerCmd.Apply<T>(c,Me,1,Me,card);
 }
 void AdvanceBadge(string key,decimal value){
  if(value>0)foreach(var badge in Me.Powers.OfType<AbilityBadge>())badge.Advance(key,value);
 }
}
