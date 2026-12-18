#if GEO_TEST
using Godot;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Saves.Runs;
namespace GeoMod;
internal static class GoldTest{
 public static async Task Run(){
  if(System.Environment.GetEnvironmentVariable("GEO_MAP_REPRO")=="1"){await MapRepro();return;}
  foreach(var e in EventPreview.Events(false)){var img=e.CreateInitialPortrait(); if(img.GetWidth()<1500||img.GetHeight()<750)throw new Exception(e.Id.ToString());GD.Print("[EventArt] "+e.Id+" "+img.GetSize());}
  WhaleStrikeFx.CheckMotion();
  foreach(var a in new[]{"forms","guards","hall","whale"})GD.Print("[Mint] "+a+" "+GoldRig.Art(a).GetSize());
  var p=Player.CreateForNewRun(ModelDb.Character<Warden>(),MegaCrit.Sts2.Core.Unlocks.UnlockState.all,1);p.InitializeSeed("MINT");
  var h=p.GetRelic<Heart>()!;h.MintIntel=3;h.MintLoan=1;
  p=Player.FromSerializable(p.ToSerializable());
  var run=RunState.CreateForTest([p],new ActModel[]{
   ModelDb.Act<MegaCrit.Sts2.Core.Models.Acts.Overgrowth>(),ModelDb.Act<MegaCrit.Sts2.Core.Models.Acts.Hive>(),
   ModelDb.Act<MegaCrit.Sts2.Core.Models.Acts.Glory>()});
  GD.Print("[Mint] intel "+p.GetRelic<Heart>()!.MintIntel+" acts "+run.Acts.Count);
  foreach(var a in run.Acts){a.GenerateRooms(run);if(a.AllEncounters.Any(e=>e is GoldEncounter))throw new Exception("polluted pool");}
  run.CurrentActIndex=2;GoldRoad.Append(run);run.CurrentActIndex=3;
  var saved=ActModel.FromSave(run.Act.ToSave());var map=new SavedActMap(SerializableActMap.FromActMap(run.Act.CreateMap(run,false)));
  GD.Print("[Mint] "+saved.BossEncounter.Id+" "+saved.BossEncounter.Title.GetFormattedText()+" rows "+map.GetRowCount()+" "+map.GetAllMapPoints().Count());
  if(saved.BossEncounter is not DuelGold||map.GetRowCount()!=6)throw new Exception("map");
  // Another mod's extra act is already at the end of the run: the invitation must
  // wait for that act, and the Golden House must still be appended after it.
  var orderPlayer=Player.CreateForNewRun(ModelDb.Character<Warden>(),MegaCrit.Sts2.Core.Unlocks.UnlockState.all,2);orderPlayer.InitializeSeed("ORDER");
  var ordered=RunState.CreateForTest([orderPlayer],new ActModel[]{
   ModelDb.Act<MegaCrit.Sts2.Core.Models.Acts.Overgrowth>(),ModelDb.Act<MegaCrit.Sts2.Core.Models.Acts.Hive>(),
   ModelDb.Act<MegaCrit.Sts2.Core.Models.Acts.Glory>(),ModelDb.Act<MegaCrit.Sts2.Core.Models.Acts.Underdocks>()});
  foreach(var a in ordered.Acts)a.GenerateRooms(ordered);
  ordered.CurrentActIndex=2;
  if(GoldRoad.CanOfferInvitation(ordered))throw new Exception("invite offered before other mod act");
  ordered.CurrentActIndex=3;
  if(!GoldRoad.CanOfferInvitation(ordered))throw new Exception("invite missing after final other mod act");
  var appendedGold=GoldRoad.Append(ordered);
  if(ordered.Acts.Count!=5||ordered.Acts[3] is GoldenHouseAct||ordered.Acts[4]!=appendedGold||appendedGold.BossEncounter is not DuelGold)throw new Exception("gold not appended last");
  if(GoldRoad.CanOfferInvitation(ordered))throw new Exception("invite repeated after appending");
  ordered.CurrentActIndex=4;
  if(GoldRoad.CanOfferInvitation(ordered))throw new Exception("invite repeated inside golden house");
  var orderedMap=ordered.Act.CreateMap(ordered,false);
  if(ordered.Act is not GoldenHouseAct||orderedMap.GetRowCount()!=6||orderedMap.GetAllMapPoints().Count()!=6)throw new Exception("gold act map");
  GD.Print("[Mint] ordered acts "+string.Join(" > ",ordered.Acts.Select(a=>a.Title.GetFormattedText()))+" | map "+orderedMap.GetRowCount());
  var mapProbe=new MegaCrit.Sts2.Core.Nodes.Screens.Map.NMapScreen();
  var staleBoss=new MegaCrit.Sts2.Core.Nodes.Screens.Map.NBossMapPoint();staleBoss.Free();
  var secondBossSlot=HarmonyLib.AccessTools.Field(typeof(MegaCrit.Sts2.Core.Nodes.Screens.Map.NMapScreen),"_secondBossPointNode");
  secondBossSlot.SetValue(mapProbe,staleBoss);
  GoldRoad.ResetStaleMapNodes(mapProbe);
  if(secondBossSlot.GetValue(mapProbe)!=null)throw new Exception("stale second boss node not cleared");
  GD.Print("[Mint] stale A10 second-boss node cleared");
  // With a real extra-act mod installed, build the same default list the lobby uses.
  var defaultActs=ActModel.GetRandomList(new MegaCrit.Sts2.Core.Random.Rng(12345UL,"act_selection"),MegaCrit.Sts2.Core.Unlocks.UnlockState.all,false).ToList();
  if(defaultActs.Count>3){
   var livePlayer=Player.CreateForNewRun(ModelDb.Character<Warden>(),MegaCrit.Sts2.Core.Unlocks.UnlockState.all,3);livePlayer.InitializeSeed("LIVEACTS");
   var live=RunState.CreateForTest([livePlayer],defaultActs);
   foreach(var a in live.Acts.Skip(1))a.SetSharedAncientSubset(ModelDb.AllSharedAncients.ToList());
   foreach(var a in live.Acts)a.GenerateRooms(live);
   live.CurrentActIndex=2;
   if(GoldRoad.CanOfferInvitation(live))throw new Exception("real extra act: invitation too early");
   live.CurrentActIndex=live.Acts.Count-1;
   if(!GoldRoad.CanOfferInvitation(live))throw new Exception("real extra act: invitation missing");
   var otherMap=live.Act.CreateMap(live,false);
   if(defaultActs.Any(a=>a.GetType().Name=="ShinjukuAct")&&otherMap.GetType().Name!="ShinjukuMap")throw new Exception("other mod map was replaced");
   var liveGold=GoldRoad.Append(live);
   if(live.Acts.Count!=defaultActs.Count+1||!ReferenceEquals(live.Acts[^1],liveGold)||liveGold.BossEncounter is not DuelGold)throw new Exception("real extra act: gold is not last");
   live.CurrentActIndex=live.Acts.Count-1;
   var liveMap=live.Act.CreateMap(live,false);
   if(live.Act is not GoldenHouseAct||liveMap.GetType().Name!="GoldMap"||liveMap.GetRowCount()!=6)throw new Exception("real extra act: gold map");
   GD.Print("[Mint] real default acts "+string.Join(" > ",live.Acts.Select(a=>a.Title.GetFormattedText()))+" | other map "+otherMap.GetType().Name+" | gold map "+liveMap.GetRowCount());
  }
  GD.Print("[Mint] "+ModelDb.Event<NorthBank>().Id+" "+ModelDb.Event<MintVault>().Id);
  foreach(var enc in new EncounterModel[]{ModelDb.Encounter<MintGuard>(),ModelDb.Encounter<DebtGate>(),ModelDb.Encounter<DuelGold>()}){
   var e=enc.ToMutable();e.GenerateMonstersWithSlots(run);
   var state=new CombatState(runState:run);p.ResetCombatState();state.AddPlayer(p);
   foreach(var (mon,_) in e.MonstersWithSlots){
    var f=(GoldFoe)mon;
    var enemy=state.CreateCreature(f,CombatSide.Enemy,null);state.AddCreature(enemy);f.SetUpForCombat();f.RollMove([p.Creature]);
    GD.Print($"[Mint] {f.Id} {f.Title.GetFormattedText()} {enemy.CurrentHp} {f.Move} {string.Join(',',f.AssetPaths.Take(2))}");
    var r=f.CreateVisuals();if(GoldRig.Find(r)==null)throw new Exception("art");GoldRig.ValidateMotion(GoldRig.Find(r)!,f);r.Free();
    if(f is Childe){
     var slot=HarmonyLib.AccessTools.Field(typeof(CombatManager),"_turnState");
     if(slot.GetValue(CombatManager.Instance)!=null)throw new Exception("live battle");
     var turn=Activator.CreateInstance(slot.FieldType,state)!;
     slot.FieldType.GetProperty("IsStarting")!.SetValue(turn,false);
     slot.FieldType.GetProperty("IsInProgress")!.SetValue(turn,true);
     slot.SetValue(CombatManager.Instance,turn);try{
     for(int i=0;i<2;i++){
      if(f.ShouldDie(enemy))throw new Exception("phase");
      await f.AfterSideTurnStart(CombatSide.Player,[p.Creature],state); await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(),enemy,999,ValueProp.Unpowered,p.Creature);if(f.States().Single().key!="MintPhase")throw new Exception("phase icon");if(!f.Changing||enemy.IsHittable||state.HittableEnemies.Contains(enemy)||MegaCrit.Sts2.Core.Hooks.Hook.ShouldAllowTargeting(state,enemy,out _)||f.ShouldAllowTargeting(enemy)||enemy.CurrentHp!=1)throw new Exception($"targetable? phase={f.Phase} ch={f.Changing} hit={enemy.IsHittable} aim={f.ShouldAllowTargeting(enemy)} hp={enemy.CurrentHp} dead={enemy.IsDead} state={enemy.CombatState!=null}");await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(),enemy,999,ValueProp.Move,p.Creature);await f.AfterSideTurnEnd(new ThrowingPlayerChoiceContext(),CombatSide.Player,[p.Creature]);await f.NextMove.PerformMove([p.Creature]);f.MoveStateMachine!.OnMovePerformed(f.NextMove);await f.AfterSideTurnEnd(new ThrowingPlayerChoiceContext(),CombatSide.Enemy,[enemy]);if(!f.Changing||enemy.IsHittable||enemy.CurrentHp!=1)throw new Exception("immunity");await f.BeforeSideTurnStart(new ThrowingPlayerChoiceContext(),CombatSide.Player,[p.Creature],state);f.RollMove([p.Creature]);if(f.Move!=(i==0?"EDGE":"LAND"))throw new Exception("wrong opening move");if(!enemy.IsHittable||f.Phase!=i+1)throw new Exception("phase transition failed");
      GD.Print($"[Mint] phase {f.Phase} hp={enemy.CurrentHp} {f.Move}");
     }
     if(!f.ShouldDie(enemy))throw new Exception("death");await f.AfterSideTurnStart(CombatSide.Player,[p.Creature],state); var ms=f.MoveStateMachine!.States;await ((MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)ms["CALL"]).PerformMove([p.Creature]);f.SetMoveImmediate((MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)ms["WHALE"],true);if(f.States().Last().value!=60)throw new Exception("seal");f.Pulse(3);if(f.States().Last().value!=45)throw new Exception("pulse");GD.Print("[Mint] whale 60 -> 45");await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(),enemy,45,ValueProp.Unpowered,p.Creature);GD.Print("[Mint] whale "+f.States().Last().key);if(f.Move!="BREAK"||f.States().Last().key!="MintBreak")throw new Exception("whale");}finally{slot.SetValue(CombatManager.Instance,null);}
    }
   }
   state.RemoveCreature(p.Creature);
  }
  foreach(var visit in new EventModel[]{ModelDb.Event<NorthBank>(),ModelDb.Event<MintVault>()}){
   var ev=visit.ToMutable();await ev.BeginEvent(p,null,false);
   GD.Print("[Mint] "+ev.Title.GetFormattedText()+" "+string.Join(",",ev.CurrentOptions.Select(x=>x.Title.GetFormattedText())));
   await ev.CurrentOptions[2].Chosen();if(!ev.IsFinished)throw new Exception("visit");
  }
  foreach(int decision in new[]{2,3,4,5}){
   var buyer=Player.CreateForNewRun(ModelDb.Character<Warden>(),MegaCrit.Sts2.Core.Unlocks.UnlockState.all,1);buyer.InitializeSeed("MINT");
   var buyerRun=RunState.CreateForTest([buyer]);
   var contract=ModelDb.Event<Ledger>().ToMutable();await contract.BeginEvent(buyer,null,false);
   await contract.CurrentOptions.Last().Chosen();
   var seal=buyer.GetRelic<Heart>()!;
   if(seal.MintDebt!=1||buyer.Gold!=300)throw new Exception("credit");
   seal.MintDeals=10;
   var bank=ModelDb.Event<NorthBank>().ToMutable();await bank.BeginEvent(buyer,null,false);
   await bank.CurrentOptions[decision-2].Chosen();
   if(bank.IsFinished||bank.CurrentOptions.Count!=3||seal.MintDebt!=decision)throw new Exception("debt");
   await bank.CurrentOptions[1].Chosen();
   if(!bank.IsFinished||seal.MintIntel!=2)throw new Exception("intel");
   GD.Print($"[Mint] settlement {decision} gold={buyer.Gold}");
  }
  var rm=RunManager.Instance;
  rm.SetUpTest(run,new MegaCrit.Sts2.Core.Multiplayer.NetSingleplayerGameService());
  rm.Launch();
  foreach(bool answer in new[]{false,true}){
   var vote=GoldRoad.Vote(rm,run);
   var ui=((SceneTree)Godot.Engine.GetMainLoop()).Root.GetChildren().OfType<CanvasLayer>().Last(x=>x.Layer==125);
   var button=ui.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text.StartsWith(answer?"赴约":"婉拒"));
   button.EmitSignal(Button.SignalName.Pressed);if(await vote!=answer)throw new Exception("invitation");
   GD.Print("[Mint] vote "+answer);
  }
  await MegaCrit.Sts2.Core.Assets.PreloadManager.LoadRunAssets([p.Character]);await rm.SetActInternal(3);
  GD.Print("[Mint] generated "+run.Act.Title.GetFormattedText()+" "+run.Map.GetRowCount());
  foreach(var type in new[]{MegaCrit.Sts2.Core.Rooms.RoomType.Monster,MegaCrit.Sts2.Core.Rooms.RoomType.Elite,MegaCrit.Sts2.Core.Rooms.RoomType.Boss}){
   var room=(MegaCrit.Sts2.Core.Rooms.CombatRoom)HarmonyLib.AccessTools.Method(typeof(RunManager),"CreateRoom").Invoke(rm,[type,MapPointType.Unassigned,null])!;
   if(room.Encounter is not GoldEncounter)throw new Exception("native room");
   GD.Print("[Mint] room "+room.Encounter.Id);
  }
  var snapshot=rm.ToSave(null);GD.Print("[Mint] save "+snapshot.Acts.Count+" "+snapshot.CurrentActIndex);
  var loaded=RunState.FromSerializable(snapshot);if(loaded.Act.BossEncounter is not DuelGold||loaded.CurrentActIndex!=3)throw new Exception("restore"); GD.Print("[Mint] PASS");
 }
 static async Task MapRepro(){
  var p=Player.CreateForNewRun(ModelDb.Character<Warden>(),MegaCrit.Sts2.Core.Unlocks.UnlockState.all,1);p.InitializeSeed("MAPREPRO");p=Player.FromSerializable(p.ToSerializable());
  var acts=ActModel.GetRandomList(new MegaCrit.Sts2.Core.Random.Rng(12345UL,"act_selection"),MegaCrit.Sts2.Core.Unlocks.UnlockState.all,false).ToList();
  acts[2]=ModelDb.Act<MegaCrit.Sts2.Core.Models.Acts.Glory>();
  GD.Print("[Mint] repro acts "+string.Join(" > ",acts.Select(a=>a.Title.GetFormattedText())));
  var run=RunState.CreateForTest([p],acts,ascensionLevel:10);
  foreach(var a in run.Acts.Skip(1))a.SetSharedAncientSubset(ModelDb.AllSharedAncients.ToList());
  foreach(var a in run.Acts)a.GenerateRooms(run);
  var third=run.Acts[2];third.SetSecondBossEncounter(third.AllBossEncounters.First(e=>e.Id!=third.BossEncounter.Id));
  GD.Print("[Mint] repro third secondboss="+third.SecondBossEncounter?.Id);
  GoldRoad.Append(run);
  var rm=RunManager.Instance;rm.SetUpTest(run,new MegaCrit.Sts2.Core.Multiplayer.NetSingleplayerGameService());rm.Launch();
  await MegaCrit.Sts2.Core.Assets.PreloadManager.LoadRunAssets([p.Character]);
  var screen=MegaCrit.Sts2.Core.Nodes.NRun.Instance?.GlobalUi.MapScreen;
  var secondField=HarmonyLib.AccessTools.Field(typeof(MegaCrit.Sts2.Core.Nodes.Screens.Map.NMapScreen),"_secondBossPointNode");
  for(int i=0;i<run.Acts.Count;i++){
   GD.Print("[Mint] repro enter "+i+" "+run.Acts[i].Title.GetFormattedText()+" type="+run.Acts[i].GetType().Name);
   await rm.SetActInternal(i);
   GD.Print("[Mint] repro entered "+i+" map="+run.Map.GetType().Name+" rows="+run.Map.GetRowCount()+" mapSecond="+(run.Map.SecondBossMapPoint!=null)+" screen="+(screen!=null)+" node="+(screen==null?"n/a":secondField.GetValue(screen)));
   await Task.Delay(120);
   var held=screen==null?null:secondField.GetValue(screen);GD.Print("[Mint] repro afterfree "+i+" node="+held+" valid="+(held is GodotObject heldObj && GodotObject.IsInstanceValid(heldObj)));
  }
  GD.Print("[Mint] MAPREPRO PASS");
 }
}
#endif





