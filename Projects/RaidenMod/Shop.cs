using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
namespace RaidenMod;
[HarmonyPatch(typeof(NMerchantRoom),"AfterRoomIsLoaded")]
internal static class Shop {
 static void Postfix(NMerchantRoom __instance,List<Player> ____players){
  for(int i=0;i<____players.Count&&i<__instance.PlayerVisuals.Count;i++){
   if(____players[i].Character is not Narukami)continue;
   Node root=__instance.PlayerVisuals[i];
   if(root.HasNode("EiVisitor"))continue;
   var texture=ResourceLoader.Load<Texture2D>("res://RaidenMod/Visitor.ctex");
   if(texture==null)continue;
   float scale=394f/texture.GetHeight();
   var visitor=new Sprite2D{Name="EiVisitor",Texture=texture,Centered=false,
     Offset=new Vector2(-630,-1520),Scale=Vector2.One*scale};
   foreach(var child in root.GetChildren().OfType<CanvasItem>())child.Hide();
   root.AddChild(visitor);
   var breath=visitor.CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
   breath.TweenProperty(visitor,"scale:y",scale*1.005f,1.9);
   breath.TweenProperty(visitor,"scale:y",scale,1.9);
  }
 }
}
