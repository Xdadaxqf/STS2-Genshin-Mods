using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
namespace HutaoMod;
[HarmonyPatch(typeof(NMerchantRoom),"AfterRoomIsLoaded")]
internal static class Shop {
 static void Postfix(NMerchantRoom __instance,List<Player> ____players){
  for(int i=0;i<____players.Count&&i<__instance.PlayerVisuals.Count;i++){
   if(____players[i].Character is not Walnut)continue;
   Dress(__instance.PlayerVisuals[i]);
  }
 }
 internal static void Dress(Node root){
   if(root.HasNode("HuVisitor"))return;
   var texture=ResourceLoader.Load<Texture2D>("res://HutaoMod/Visitor.ctex");
   if(texture==null)return;
   float scale=394f/texture.GetHeight();
   var visitor=new Sprite2D{Name="HuVisitor",Texture=texture,Centered=false,
     Offset=new Vector2(-259,-627),Scale=Vector2.One*scale};
   foreach(var child in root.GetChildren().OfType<CanvasItem>())child.Hide();
   root.AddChild(visitor);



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
   if(____players[i].Character is Walnut)Shop.Dress(seats[i]);
 }
}


