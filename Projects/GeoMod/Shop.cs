using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
namespace GeoMod;
[HarmonyPatch(typeof(NMerchantRoom),"AfterRoomIsLoaded")]
internal static class Shop {
 static void Postfix(NMerchantRoom __instance,List<Player> ____players){
  for(int i=0;i<____players.Count&&i<__instance.PlayerVisuals.Count;i++){
   if(____players[i].Character is not Warden)continue;
   Dress(__instance.PlayerVisuals[i]);
  }
 }
 internal static void Dress(Node root){
  if(root.HasNode("GeoVisitor"))return;
  var texture=ResourceLoader.Load<Texture2D>("res://GeoMod/Visitor.ctex");
  if(texture==null)return;
  foreach(var child in root.GetChildren().OfType<CanvasItem>())child.Hide();
  QuietPose.Place(root,texture,"GeoVisitor",Vector2.Zero,394,0,false);
 }
}
