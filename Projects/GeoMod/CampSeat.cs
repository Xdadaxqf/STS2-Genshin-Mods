using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using static System.MathF;
namespace GeoMod;

[HarmonyPatch(typeof(NRestSiteCharacter),nameof(NRestSiteCharacter._Ready))]
internal static class CampSeat {
 static void Postfix(NRestSiteCharacter __instance,int ____characterIndex){
  if(__instance.Player?.Character is not Warden)return;
  Dress(__instance,__instance.Hitbox,____characterIndex);
 }
 internal static void Dress(NRestSiteCharacter root,Control box,int seat){
  if(root.HasNode("GeoCamper"))return;
  var art=seat is 1 or 2?"Doze":"Camp";
  var tex=ResourceLoader.Load<Texture2D>("res://GeoMod/"+art+".ctex");
  if(tex==null)return;
  var local=box.GetParent<Control>().GetTransform()*box.GetTransform();
  var anchor=local*new Vector2(box.Size.X*.5f,box.Size.Y);
  float height=box.Size.Y*local.Y.Length()*.98f;
  QuietPose.Place(root,tex,"GeoCamper",anchor,height,seat,true);
  foreach(var child in root.GetChildren().OfType<Node2D>())
   if(child.GetClass()=="SpineSprite")child.Hide();
 }
}
internal static class QuietPose {
 internal static void Place(Node root,Texture2D tex,string name,Vector2 feet,float height,int seat,bool seated){
  // Native FlipX mirrors direct Sprite2D children, including this pose's entire local rig.
  var pivot=new Sprite2D{Name=name,Position=feet,Scale=Vector2.One*(height/tex.GetHeight())};
  var size=tex.GetSize();
  var mesh=new SovereignRig.Skin(pivot,tex,"Cloth",new Rect2(Vector2.Zero,size),16,24);
  void Pose(float t){
   float phase=t*(1.47f+.064f*seat)+seat*1.81f;
   float breath=Sin(phase),shift=Sin(phase*.57f);
   float glance=Pow(.5f+.5f*Sin(phase*.48f),5);
   mesh.Update(v=>{
    float x=v.X/size.X,y=v.Y/size.Y;
    var rest=v-size*new Vector2(.5f,1);
    float torso=1-Mathf.SmoothStep(.27f,seated?.60f:.69f,y);
    if(seated)return rest+size*new Vector2(.003f*shift,-.006f*breath)*torso;
    float collar=1-Mathf.SmoothStep(.105f,.223f,y);
    var nod=(v-size*new Vector2(.55f,.18f));
    var wind=Mathf.SmoothStep(.40f,.73f,y)*(1-Mathf.SmoothStep(.21f,.37f,x)+Mathf.SmoothStep(.76f,.9f,x));
    return rest+size*new Vector2(.012f*shift,-.007f*breath)*torso+
      (nod.Rotated(.068f*glance-.013f*breath)-nod)*collar+
      new Vector2(10*Sin(phase*1.3f-y*6),6*Sin(phase*1.5f+x*5))*wind;
   });
  }
  Pose(0);
  pivot.TreeEntered+=()=>{
   var tween=pivot.CreateTween().SetLoops();
   tween.TweenMethod(Callable.From<float>(Pose),0f,3600f,3600);
  };
  root.AddChild(pivot);
 }
}
