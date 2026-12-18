#if DREAM_TEST
using Godot;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Unlocks;
using HarmonyLib;
namespace RaidenMod;
internal static class DreamTest{
 internal static async void Run(){
 var tree=(SceneTree)Godot.Engine.GetMainLoop();
 try{
 if(System.Environment.GetEnvironmentVariable("DREAM_ROUTES") is "solo" or "both" ){
  bool both=System.Environment.GetEnvironmentVariable("DREAM_ROUTES")=="both";
  foreach(int count in new[]{1,4}){
   var party=Enumerable.Range(1,count).Select(i=>{
    var player=Player.CreateForNewRun(ModelDb.Character<MegaCrit.Sts2.Core.Models.Characters.Ironclad>(),UnlockState.all,(ulong)i);
    player.InitializeSeed("ROUTE");return player;
   }).ToList();
   var route=RunState.CreateForTest(party,ActModel.GetRandomList(new MegaCrit.Sts2.Core.Random.Rng(12345UL,"act_selection"),UnlockState.all,false).ToList());
   foreach(var a in route.Acts.Skip(1))a.SetSharedAncientSubset(ModelDb.AllSharedAncients.ToList());
   foreach(var a in route.Acts)a.GenerateRooms(route);
   route.CurrentActIndex=route.Acts.Count-2;
   if(DreamRoad.ShouldAppend(route))throw new Exception("early dream");
   route.CurrentActIndex++;
   if(!DreamRoad.ShouldAppend(route))throw new Exception("no dream");
   DreamRoad.Append(route);
   var gold=both?AccessTools.TypeByName("GeoMod.GoldRoad"):null;
   bool GoldReady()=>both&&(bool)AccessTools.Method(gold,"ShouldAppend").Invoke(null,[route])!;
   if(GoldReady())throw new Exception("simultaneous append");
   route.CurrentActIndex++;
   if(ActModel.FromSave(route.Act.ToSave()).BossEncounter is not DreamDuel||route.Act.CreateMap(route,false).GetRowCount()!=2)throw new Exception("dream map");
   if(both){
    if(!GoldReady())throw new Exception("no gold");
    AccessTools.Method(gold,"Append").Invoke(null,[route]);route.CurrentActIndex++;
    if(ActModel.FromSave(route.Act.ToSave()).BossEncounter.GetType().Name!="DuelGold"||route.Act.CreateMap(route,false).GetRowCount()!=6)throw new Exception("gold map");
   }
   if(DreamRoad.ShouldAppend(route)||GoldReady())throw new Exception("duplicate");
   GD.Print("[Routes] PASS Ironclad x"+count+" "+string.Join(" > ",route.Acts.Select(a=>a.Title.GetFormattedText())));
  }
  tree.Quit();return;
 }
 await DreamRig.CheckHands(tree,System.Environment.GetEnvironmentVariable("DREAM_VIEW"));
 var p=Player.CreateForNewRun(ModelDb.Character<Narukami>(),UnlockState.all,1);p.InitializeSeed("DREAM");
 var w=Player.CreateForNewRun(ModelDb.AllCharacters.Single(x=>x.GetType().Name=="Warden"),UnlockState.all,2);w.InitializeSeed("DREAM");
 var run=RunState.CreateForTest([p,w],[ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>(),ModelDb.Act<Underdocks>()]);
 foreach(var a in run.Acts)a.GenerateRooms(run);
 run.CurrentActIndex=2;if(DreamRoad.ShouldAppend(run))throw new Exception("early");
 run.CurrentActIndex=3;if(!DreamRoad.ShouldAppend(run))throw new Exception("missing");
 run.Act.SetRooms(new MegaCrit.Sts2.Core.Rooms.RoomSet{Boss=run.Act.BossEncounter});
 var act=DreamRoad.Append(run);run.CurrentActIndex++;
 var saved=ActModel.FromSave(act.ToSave());
 var map=new SavedActMap(SerializableActMap.FromActMap(act.CreateMap(run,false)));
 GD.Print("[Dream] "+saved.Id+" "+saved.Title.GetFormattedText()+" "+saved.BossEncounter.Title.GetFormattedText()+" "+map.GetRowCount());
 if(saved.BossEncounter is not DreamDuel||map.GetRowCount()!=2||DreamRoad.ShouldAppend(run))throw new Exception("restore");
 var geo=AccessTools.TypeByName("GeoMod.GoldRoad");
 if(!(bool)AccessTools.Method(geo,"ShouldAppend").Invoke(null,[run])!)throw new Exception("geo");
 AccessTools.Method(geo,"Append").Invoke(null,[run]);run.CurrentActIndex++;
 if(DreamRoad.ShouldAppend(run))throw new Exception("repeat");
 GD.Print("[Dream] "+string.Join(" ",run.Acts.Select(x=>x.Id)));
 var e=ModelDb.Encounter<DreamDuel>().ToMutable();e.GenerateMonstersWithSlots(run);
 var state=new CombatState(runState:run);p.ResetCombatState();state.AddPlayer(p);
 var f=(DreamShogun)e.MonstersWithSlots.Single().Item1;
 var enemy=state.CreateCreature(f,CombatSide.Enemy,null);state.AddCreature(enemy);f.SetUpForCombat();f.RollMove([p.Creature]);
 var r=f.CreateVisuals();for(int i=0;i<3;i++)DreamRig.Find(r)!.SetPhase(i);r.Free();
 GD.Print("[Dream] "+f.Title.GetFormattedText()+" "+f.NextMove.Id);
var slot=HarmonyLib.AccessTools.Field(typeof(CombatManager),"_turnState");
     if(slot.GetValue(CombatManager.Instance)!=null)throw new Exception("live battle");
     var turn=Activator.CreateInstance(slot.FieldType,state)!;
     slot.FieldType.GetProperty("IsStarting")!.SetValue(turn,false);
     slot.FieldType.GetProperty("IsInProgress")!.SetValue(turn,true);
     slot.SetValue(CombatManager.Instance,turn);try{
      var c=new ThrowingPlayerChoiceContext();
 for(int i=0;i<2;i++){
 await CreatureCmd.Damage(c,enemy,9999,ValueProp.Unpowered,p.Creature);
 if(!f.Changing||enemy.IsHittable)throw new Exception($"lock {f.Changing} {enemy.CurrentHp} {enemy.IsHittable}");
 await f.NextMove.PerformMove([p.Creature]);f.MoveStateMachine!.OnMovePerformed(f.NextMove);
 await f.BeforeSideTurnStart(c,CombatSide.Player,[p.Creature],state);f.RollMove([p.Creature]);
 GD.Print("[Dream] phase "+f.Phase+" "+enemy.CurrentHp+" "+f.NextMove.Id);
 if(f.Phase!=i+1||f.NextMove.Id!=(i==0?"STORM":"A"))throw new Exception("phase");
 }
 await ((MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)f.MoveStateMachine!.States["E"]).PerformMove([p.Creature]);
 await CreatureCmd.Damage(c,enemy,119,ValueProp.Unpowered,p.Creature);
 if(f.NextMove.Id=="STOP")throw new Exception("early interrupt");
 await CreatureCmd.Damage(c,enemy,1,ValueProp.Unpowered,p.Creature);
 if(f.NextMove.Id!="STOP")throw new Exception("missed interrupt");
 GD.Print("[Dream] 119+1 STOP PASS");
 var clock=Time.GetTicksMsec();
 await CreatureCmd.Damage(c,enemy,9999,ValueProp.Unpowered,p.Creature);
 if(!enemy.IsDead)throw new Exception("survived");
 GD.Print("[Dream] defeat ms "+(Time.GetTicksMsec()-clock));
 if(Time.GetTicksMsec()-clock>3000)throw new Exception("delayed defeat");
 }finally{slot.SetValue(CombatManager.Instance,null);}
 GD.Print("[Dream] PASS");
 }catch(Exception ex){GD.Print("[Dream] FAIL "+ex);}
 tree.Quit();
 }
}
#endif




