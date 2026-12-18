#if GEO_TEST
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Runs;
namespace GeoMod;
internal static class FoePreview {
 internal static async Task Render(SubViewport vp,string folder){
  vp.Size=new(1280,720);
  var stage=new Node2D();vp.AddChild(stage);
  stage.AddChild(new Sprite2D{Texture=GoldRig.Art("hall"),Position=new(640,360),Scale=Vector2.One*(1280f/1672f),Modulate=new(.58f,.61f,.71f)});
  var p=Player.CreateForNewRun(ModelDb.Character<Warden>(),MegaCrit.Sts2.Core.Unlocks.UnlockState.all,1);p.InitializeSeed("GOLDUI");
  var run=RunState.CreateForTest([p]);var state=new CombatState(runState:run);p.ResetCombatState();state.AddPlayer(p);
  var m=(Childe)ModelDb.Monster<Childe>().ToMutable();
  var enemy=state.CreateCreature(m,CombatSide.Enemy,null);state.AddCreature(enemy);
  m.SetUpForCombat();m.RollMove([p.Creature]);m.Phase=2;
  await CreatureCmd.SetMaxAndCurrentHp(enemy,450);
  var hero=SovereignRig.Create();stage.AddChild(hero);hero.Position=new(239,550);
  var boss=m.CreateVisuals();stage.AddChild(boss);boss.Position=new(955,550);GoldRig.Find(boss)!.SetFrame(2);
  var shell=ResourceLoader.Load<PackedScene>(NCreature.AssetPaths.First()).Instantiate();
  var hp=shell.GetNode<NCreatureStateDisplay>("%HealthBar");hp.GetParent().RemoveChild(hp);shell.Free();
  stage.AddChild(hp);hp.SetCreature(enemy);hp.Position=new(955,566);hp.SetCreatureBounds(boss.GetNode<Control>("%Bounds"));hp.Show();hp.Modulate=Colors.White;
  var bar=hp.GetNode<NPowerContainer>("%PowerContainer");var row=new BadgeRow(bar);
  await ((MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)m.MoveStateMachine!.States["CALL"]).PerformMove([p.Creature]);
  row.DisplayStates(m.States());
  var bubble=NSpeechBubbleVfx.Create("听见潮声了吗？",DialogueSide.Right,boss.GetNode<Marker2D>("%TalkPos").GlobalPosition,6)!;
  stage.AddChild(bubble);
  await vp.ToSignal(vp.GetTree().CreateTimer(.87),SceneTreeTimer.SignalName.Timeout);
  await vp.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
  using(var frame=vp.GetTexture().GetImage())frame.SavePng(System.IO.Path.Combine(folder,"speech.png"));
  GD.Print("[FoeUI] bubble="+bubble.GlobalPosition+" bar="+bar.GlobalPosition);
  var icon=bar.GetNode<Control>("GeoCounters/MintWhale");
  icon.EmitSignal(Control.SignalName.MouseEntered);
  if(row.ActiveTip?.IsInsideTree()!=true)throw new Exception("no tooltip");
  m.Pulse(3);row.DisplayStates(m.States());
  if(m.States().Last().value!=65||row.ActiveTip?.IsInsideTree()!=true)throw new Exception("no live update");
  row.DisplayStates(("MintArmor",null,""),("MintBreak",null,""));
  if(icon.Visible||row.ActiveTip!=null)throw new Exception("stale tip");
  foreach(string name in "Aim Miss Medic Maul Dent Blade Open Flow Volt Armor Whale Break Phase".Split()){
   var tip=Terms.Tip("Mint"+name);
   if(tip.Icon==null||string.IsNullOrWhiteSpace(tip.Title)||tip.Title.Contains("GEO_MOD")||tip.Description.Contains("GEO_MOD"))throw new Exception("bad icon "+name);
  }
  GD.Print("[FoeUI] 13 icons + live hover + dismissal PASS");
 }
}
#endif

