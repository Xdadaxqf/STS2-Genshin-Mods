#if GEO_TEST
using Godot;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.Runs;
namespace GeoMod;
internal static class UpgradeTest{
 internal static async Task Run(Warden hero){
  var p=Player.CreateForNewRun(hero,UnlockState.all,1);
  p.InitializeSeed("GEOUPGRADE");
  RunState.CreateForTest([p]);
  var touch=(TouchOfOrobas)ModelDb.Relic<TouchOfOrobas>().ToMutable();
  bool ok=touch.SetupForPlayer(p);
  GD.Print("[Upgrade] "+ok+" "+touch.UpgradedRelic);
  if(!ok||touch.UpgradedRelic!=ModelDb.Relic<ImperialHeart>().Id)return;
  p.AddRelicInternal(touch,silent:true);
  await touch.AfterObtained();
  var saved=Player.FromSerializable(p.ToSerializable());
  var upgraded=HeartLogic.Find(saved);
  if(upgraded is not ImperialHeart || saved.GetRelic<Heart>()!=null)throw new Exception("upgrade missing");
  await upgraded.BeforeCombatStart();
  var run=RunState.CreateForTest([saved]);var state=new CombatState(runState:run);saved.ResetCombatState();state.AddPlayer(saved);
  GD.Print("[Upgrade] restored "+upgraded.Title.GetFormattedText()+" jade="+upgraded.ShieldValue);
 }
}
#endif

