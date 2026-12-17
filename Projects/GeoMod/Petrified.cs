using MegaCrit.Sts2.Core.Entities.Powers;
namespace GeoMod;
[RegisterPower]
public sealed class Petrified:ModPowerTemplate {
 public override PowerType Type=>PowerType.Debuff;
 public override PowerStackType StackType=>PowerStackType.Single;
 public override string CustomIconPath=>"res://GeoMod/TipStun.ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side,IEnumerable<Creature> participants){
  if(participants.Contains(Owner))await PowerCmd.Remove(this);
 }
}
