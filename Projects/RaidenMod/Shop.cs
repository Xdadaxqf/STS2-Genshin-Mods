using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
namespace RaidenMod;
[HarmonyPatch(typeof(NMerchantRoom),"AfterRoomIsLoaded")]
internal static class Shop {
 static void Postfix(NMerchantRoom __instance,List<Player> ____players){
  for(int i=0;i<____players.Count&&i<__instance.PlayerVisuals.Count;i++){
   if(____players[i].Character is not Narukami)continue;
   Dress(__instance.PlayerVisuals[i]);
  }
 }
 internal static void Dress(Node root){
   if(root.HasNode("EiVisitor"))return;
   var texture=ResourceLoader.Load<Texture2D>("res://RaidenMod/Visitor.ctex");
   if(texture==null)return;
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

[HarmonyPatch(typeof(NFakeMerchant),"AfterRoomIsLoaded")]
internal static class FakeShop {
 static void Postfix(Control ____characterContainer,List<Player> ____players){
  // Vanilla and RitsuLib both move each newly created booth to sibling zero.
  var seats=____characterContainer.GetChildren()
    .Where(n=>n is NMerchantCharacter or NCreatureVisuals).Reverse().ToArray();
  if(seats.Length!=____players.Count)return;
  for(int i=0;i<seats.Length;i++)
   if(____players[i].Character is Narukami)Shop.Dress(seats[i]);
 }
}
