#if HU_TEST
using Godot;
namespace HutaoMod;
public sealed partial class Walnut{
 internal async Task CheckMotion(){
  var tree=(SceneTree)Godot.Engine.GetMainLoop();
  var root=new Node2D();var body=new Node2D{Name="Visuals"};root.AddChild(body);
  PlumRig.Attach(body);tree.Root.AddChild(root);
  var machine=SetupCustomCombatAnimationStateMachine(root,this)!;
  foreach(var (cue,expected) in new[]{("Attack","Attack"),("Heavy","Heavy"),("Hit","Hurt"),("Skill","Cast")}){
   machine.SetTrigger(cue);
   if(machine.Current?.Id!=expected)throw new Exception("motion "+cue);
   await tree.ToSignal(tree.CreateTimer(.06),SceneTreeTimer.SignalName.Timeout);
  }
  for(int wait=0;wait<300&&(machine.Current?.Id!="Idle"||body.Position.Length()>.1f);wait++)await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
  if(machine.Current?.Id!="Idle"||body.Position.Length()>.1f)throw new Exception("recovery "+machine.Current?.Id+" "+body.Position);
  machine.Dispose();root.QueueFree();GD.Print("[HT] animation triggers and recovery PASS");
 }
 internal void CheckVisual(){var rig=TryCreateCreatureVisuals()!;GD.Print("[HT] combat "+rig.GetNode<Polygon2D>("Visuals/HuTao/Silk").Texture.GetSize());rig.Free();}
}
static class Probe{
 public static async void Test(){
 try{
 if(System.Environment.GetEnvironmentVariable("HU_FRAMES")=="1"){await Frames.Run();((SceneTree)Godot.Engine.GetMainLoop()).Quit();return;}
 if(System.Environment.GetEnvironmentVariable("HU_DOUBLE")=="1"){await DoubleCheck.Run();((SceneTree)Godot.Engine.GetMainLoop()).Quit();return;}
 if(System.Environment.GetEnvironmentVariable("HU_TEAM")=="1"){await TeamChecks.Run();((SceneTree)Godot.Engine.GetMainLoop()).Quit();return;}
 var w=ModelDb.Character<Walnut>();GD.Print($"[HT] {w.Id} {w.Title.GetFormattedText()} deck={w.StartingDeck.Count()} starter={w.StartingRelics.Count}");
 await AdditionChecks.Visits();var pl=Player.CreateForNewRun(w,MegaCrit.Sts2.Core.Unlocks.UnlockState.all,1);pl.InitializeSeed("HT");
 var restored=Player.FromSerializable(pl.ToSerializable());
 if(restored.Deck.Cards.Count!=10||restored.GetRelic<PlumHat>()==null)throw new Exception("load");
 w.CheckVisual();await w.CheckMotion();
 var icon=w.Icon;GD.Print("[HT] icon "+icon.Name);icon.Free();
 var select=ResourceLoader.Load<PackedScene>(w.CustomCharacterSelectBgPath).Instantiate();
 GD.Print("[HT] poster "+select.GetNode<TextureRect>("Walnut").Texture.GetSize());select.Free();
 var shop=ResourceLoader.Load<PackedScene>(w.MerchantAnimPath).Instantiate();Shop.Dress(shop);
 GD.Print("[HT] shop "+shop.GetNode<Sprite2D>("HuVisitor").Texture.GetSize());shop.Free();
 foreach(var ca in w.StartingDeck.Append(ModelDb.Card<ButterflySpear>()).Distinct()){
 var m=ca.ToMutable();var orig=m.GetDescriptionForPile(PileType.None);m.UpgradeInternal();GD.Print($"[HT] {m.Id} {m.Title} {orig} => {m.GetDescriptionForPile(PileType.None)}");}
 GD.Print("[HT] refined "+ModelDb.Relic<GoldenHat>().Id);
 var run=MegaCrit.Sts2.Core.Runs.RunState.CreateForTest([restored]);
 var tooth=ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth>();
 var card=(CardModel)HarmonyLib.AccessTools.Method(tooth.GetType(),"GetTranscendenceStarterCard").Invoke(tooth,[restored])!;
 if(card is not SecretSpear)throw new Exception("wrong card");
 foreach(var upgraded in new[]{false,true}){
 if(upgraded)card.UpgradeInternal();
 var trans=(CardModel)HarmonyLib.AccessTools.Method(tooth.GetType(),"GetTranscendenceTransformedCard").Invoke(tooth,[card])!;
 if(trans is not ButterflySpear||trans.IsUpgraded!=upgraded)throw new Exception("upgrade mismatch");
 GD.Print("[HT] tooth "+trans.Id+" upgraded="+trans.IsUpgraded);}
 var refined=ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas>().GetUpgradedStarterRelic(restored.GetRelic<PlumHat>()!);
 if(refined is not GoldenHat)throw new Exception("wrong relic");GD.Print("[HT] Orobas "+refined.Id);
 restored.RemoveRelicInternal(restored.GetRelic<PlumHat>()!,true);
 restored.AddRelicInternal(ModelDb.Relic<GoldenHat>().ToMutable(),-1,true);
 var hat=restored.GetRelic<GoldenHat>()!;
 var state=new CombatState(runState:run);restored.ResetCombatState();state.AddPlayer(restored);
 var enemy=state.CreateCreature(ModelDb.Monster<MegaCrit.Sts2.Core.Models.Monsters.BigDummy>().ToMutable(),CombatSide.Enemy,null);
 state.AddCreature(enemy);enemy.Monster!.SetUpForCombat();enemy.Monster.RollMove([restored.Creature]);
 var field=HarmonyLib.AccessTools.Field(typeof(CombatManager),"_turnState");
 var turn=Activator.CreateInstance(field.FieldType,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic,null,[state],null)!;
 HarmonyLib.AccessTools.Property(field.FieldType,"IsInProgress").SetValue(turn,true);field.SetValue(CombatManager.Instance,turn);
 var c=new ThrowingPlayerChoiceContext();var me=restored.Creature;me.SetCurrentHpInternal(40);
 await hat.BeforeCombatStart();await hat.AfterPlayerTurnStart(c,restored);
 GD.Print($"[HT] gold hp={me.CurrentHp} block={me.Block} dance={hat.Dance}");
 if(me.Block!=12||hat.Dance!=1)throw new Exception("half");
 var spear=state.CreateCard<ButterflySpear>(restored);
 var play=new CardPlay{Card=spear,Player=restored,Target=enemy,ResultPile=PileType.Discard,Resources=default!,IsAutoPlay=false,PlayIndex=0,PlayCount=1};
 await spear.TryPlayTest(c,play);
 if(hat.Dance!=1||hat.Flowers[enemy]!=4)throw new Exception("spear");
 await hat.BeforeSideTurnEnd(c,me.Side,[me]);
 if(hat.Dance!=0||hat.Flowers[enemy]!=2)throw new Exception("flower");
 await hat.AfterPlayerTurnStart(c,restored);
 if(hat.Dance!=1||me.Block!=12)throw new Exception("repeated block");
 GD.Print("[HT] refined combat PASS");
 await RelicChecks.Run(restored,state,enemy,hat,c);await Edges.Check(restored,state,enemy,hat,c);
 await BalanceChecks.Check(restored,state,enemy,hat,c);await Matrix.Scan(restored,state,enemy,hat,c);
 int count=0;
 foreach(var p in System.Text.Json.JsonSerializer.Deserialize<string[]>(File.ReadAllText("ht-index.json"))!){
 if(!p.EndsWith(".ctex"))continue;
 var tex=ResourceLoader.Load<Texture2D>("res://HutaoMod/"+p);if(tex==null||tex.GetWidth()==0)throw new Exception(p);count++;}
 GD.Print("[HT] PASS textures "+count);
 }catch(Exception ex){GD.Print("[HT] FAIL "+ex);}
 ((SceneTree)Godot.Engine.GetMainLoop()).Quit();
 }
}
#endif















