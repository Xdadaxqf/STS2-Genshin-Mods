#if GEO_TEST
using Godot;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Entities.TreasureRelicPicking;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.Assets;
namespace GeoMod;
internal static class EventPreview{
 internal static IEnumerable<EventModel> Events(bool both){
  foreach(var e in new EventModel[]{ModelDb.Event<Bell>(),ModelDb.Event<Kiln>(),ModelDb.Event<Dial>(),ModelDb.Event<Ledger>(),ModelDb.Event<NorthBank>(),ModelDb.Event<MintVault>()})yield return e;
  if(both)foreach(string key in new[]{"Statue","Puppet","Sweet","Spring"})yield return ModelDb.AllSharedEvents.Single(x=>x.GetType().Namespace=="RaidenMod"&&x.GetType().Name==key);
 }
 internal static async Task Run(SubViewport vp,string folder){
  var hero=ModelDb.Character<Warden>();var ei=ModelDb.AllCharacters.Single(x=>x.GetType().Name=="Narukami");
  Player Make(CharacterModel ch,ulong id){var p=Player.CreateForNewRun(ch,UnlockState.all,id);p.InitializeSeed("ART");return p;}
  var p=Make(hero,1);var q=Make(ei,2);
  var run=RunState.CreateForTest([p,q]);
  var rm=RunManager.Instance;rm.SetUpTest(run,new MegaCrit.Sts2.Core.Multiplayer.NetSingleplayerGameService());rm.Launch();
  await PreloadManager.LoadRunAssets([hero,ei]);
  vp.Size=new(1920,1080);
  async Task Save(string key){
   await vp.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
   using var img=vp.GetTexture().GetImage();
   if(img.SavePng(System.IO.Path.Combine(folder,key+".png"))!=Error.Ok)throw new Exception(key);
   GD.Print("[EventArt] rendered "+key);
  }
  var wall=new ColorRect{Color=new("201933"),Size=new(1920,1080)};vp.AddChild(wall);
  var handTypes=new[]{ei.ArmPointingTexture,ei.ArmRockTexture,ei.ArmPaperTexture,ei.ArmScissorsTexture};
  var handNode=NHandImage.Create(q,0);vp.AddChild(handNode);handNode.SetProcess(false);
  var switcher=HarmonyLib.AccessTools.Method(typeof(NHandImage),"SetTextureToFightMove");
  var tex=handNode.GetNode<TextureRect>("TextureRect");
  var preview=new Node2D();vp.AddChild(preview);
  for(int i=0;i<4;i++){
   if(i>0){handNode.SetIsInFight(true);switcher.Invoke(handNode,[new[]{RelicPickingFightMove.Rock,RelicPickingFightMove.Paper,RelicPickingFightMove.Scissors}[i-1]]);}
   if(tex.Texture!=handTypes[i]||tex.Texture.GetSize()!=new Vector2(422,1200)||!tex.Texture.ResourcePath.StartsWith("res://RaidenMod/"))throw new Exception("hand "+i+" "+tex.Texture.ResourcePath);
   GD.Print("[EventArt] hand "+tex.Texture.ResourcePath+" "+tex.Size+" "+tex.Position);
   preview.AddChild(new Sprite2D{Texture=tex.Texture,Scale=Vector2.One*.83f,Position=new(290+448*i,589)});
  }
  handNode.SetIsInFight(false);handNode.Hide();
  await Save("Hands");handNode.QueueFree();preview.QueueFree();wall.QueueFree();
  foreach(var e in Events(true)){
   rm.EventSynchronizer.BeginEvent(e);var ev=rm.EventSynchronizer.GetEventForPlayer(e is GoldVisit or RoadEvent?p:q);
   var layout=ResourceLoader.Load<PackedScene>("res://scenes/events/default_event_layout.tscn").Instantiate<NEventLayout>();
   vp.AddChild(layout);layout.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
   layout.SetEvent(ev);layout.SetTitle(ev.Title.GetFormattedText());layout.SetDescription(ev.InitialDescription.GetFormattedText());layout.AddOptions(ev.CurrentOptions);
   var art=layout.GetNode<TextureRect>("%Portrait");
   if(art.Texture.GetWidth()<1500||!art.Texture.ResourcePath.EndsWith("/"+e.GetType().Name+".ctex"))throw new Exception("event "+art.Texture.ResourcePath);
   GD.Print("[EventArt] "+art.Texture.ResourcePath+" "+art.Texture.GetSize());
   await vp.ToSignal(vp.GetTree().CreateTimer(1.94),SceneTreeTimer.SignalName.Timeout);
   GD.Print($"[EventArt] {e.GetType().Name} last={layout.OptionButtons.Last().GetGlobalRect().End} art={art.GetGlobalRect()}");
   await Save(e.GetType().Name);layout.QueueFree();rm.EventSynchronizer.BeforeExitingRoom();
  }
  GD.Print("[EventArt] PASS");
 }
}
#endif


