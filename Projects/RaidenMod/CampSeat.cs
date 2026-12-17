using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.RestSite;
namespace RaidenMod;
[HarmonyPatch(typeof(NRestSiteCharacter),nameof(NRestSiteCharacter._Ready))]
internal static class CampSeat {
 static void Postfix(NRestSiteCharacter __instance,int ____characterIndex){
  var root=__instance;
  if(root.Player?.Character is not Narukami || root.HasNode("EiCamper"))return;
  var tex=ResourceLoader.Load<Texture2D>("res://RaidenMod/Camp.ctex");
  if(tex==null)return;
  var box=root.Hitbox;
  var local=box.GetParent<Control>().GetTransform()*box.GetTransform();
  var anchor=local*new Vector2(box.Size.X*.5f,box.Size.Y);
  var height=box.Size.Y*local.Y.Length()*.98f;
  if(height<=0)return;
  // Native FlipX mirrors the direct child. Keep breathing local to the seated figure.
  var pivot=new Sprite2D{Name="EiCamper",Position=anchor,Scale=Vector2.One*(height/tex.GetHeight())};
  var art=new Sprite2D{Texture=tex,Centered=false,Offset=-tex.GetSize()*new Vector2(.5f,1f)};
  pivot.AddChild(art);
  root.AddChild(pivot);
  foreach(var child in root.GetChildren().OfType<Node2D>())
   if(child.GetClass()=="SpineSprite")child.Hide();
  var period=2.1-.07*____characterIndex;
  var breath=art.CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
  breath.TweenProperty(art,"scale:y",1.006f,period);
  breath.TweenProperty(art,"scale:y",1f,period);
 }
}
