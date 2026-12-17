using MegaCrit.Sts2.Core.Entities.Powers;
namespace RaidenMod;
public abstract class StormStatus(int key):ModPowerTemplate {
 internal int Key=>key;
 public override PowerType Type=>PowerType.Buff;
 public override PowerStackType StackType=>PowerStackType.Counter;
 public override string CustomIconPath=>"res://RaidenMod/"+GetType().Name+".ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 int shown;
 public override int DisplayAmount=>shown;
 internal void Show(int n){if(n==shown)return;shown=n;InvokeDisplayAmountChanged();}
}
public abstract partial class EngineRelic {
 void UpdateVisible(){foreach(var badge in Me.Powers.OfType<StormStatus>())badge.Show(Level(badge.Key));}
 async Task SyncBadge<T>(PlayerChoiceContext c,int key) where T:StormStatus {
  var n=Level(key);
  var badge=Me.Powers.OfType<T>().FirstOrDefault();
  if(n<=0){if(badge!=null)await PowerCmd.Remove(badge);return;}
  if(badge==null){
   await PowerCmd.Apply<T>(c,Me,1,Me,null);
   badge=Me.Powers.OfType<T>().FirstOrDefault();
  }
  badge?.Show(n);
 }
}
