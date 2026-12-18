using Godot;
namespace GeoMod;
internal sealed partial class GoldRig {
 sealed class JointPose {
  internal readonly Node2D Root;
  readonly Node2D[] bones=new Node2D[3];
  public JointPose(int form,Texture2D tex){
   var parts=DuelJoints.Parts(form);
   float size=form==2?419:351;
   Root=new Node2D{Name="DuelPose"+form,Position=new(-size/2,-size),Scale=Vector2.One*(size/724)};
   Vector2 last=Vector2.Zero;
   for(int i=0;i<3;i++){
    var pivot=new Vector2(parts[0][2*i],parts[0][2*i+1]);
    bones[i]=new Node2D{Name=new[]{"Shoulder","Elbow","Wrist"}[i],Position=pivot-last};
    (i==0?Root:bones[i-1]).AddChild(bones[i]);last=pivot;
   }
   for(int i=1;i<=4;i++){
    int[] src=parts[i];int k=i-2;
    var origin=k<0?Vector2.Zero:new Vector2(parts[0][2*k],parts[0][2*k+1]);
    var xy=new Vector2[src.Length/2];var texels=new Vector2[xy.Length];
    for(int j=0;j<xy.Length;j++){
     var p=new Vector2(src[2*j],src[2*j+1]);
     xy[j]=p-origin;texels[j]=p+new Vector2(724*form,0);
    }
    var part=new Polygon2D{Texture=tex,Polygon=xy,UV=texels,TextureFilter=CanvasItem.TextureFilterEnum.Linear};
    var parent=k<0?Root:bones[k];parent.AddChild(part);
    // Arm under the torso, forearm and glove above the upper arm.
    if(k>=0)parent.MoveChild(part,0);
   }
  }
  public void Tick(int form,float time){
   var angles=DuelJoints.Angles(form,time);
   bones[0].Rotation=(float)angles.shoulder; bones[1].Rotation=(float)angles.elbow; bones[2].Rotation=(float)angles.wrist;
  }
 }
 readonly JointPose?[] poses=new JointPose?[3];
 JointPose? showing;
 void PoseDuel(bool idle){
  JointPose? next=idle?poses[phase]??=new JointPose(phase,Art("forms")):null;
  if(next!=showing){
   showing?.Root.Hide();showing=next;
   if(next!=null){
    if(next.Root.GetParent()==null)suit.AddChild(next.Root);
    next.Root.Show();
   }
  }
  // SelfModulate only hides the old sheet; the children keep the hit/status tint.
  suit.SelfModulate=idle?Colors.Transparent:Colors.White;
  next?.Tick(phase,clock);
  System.Array.Copy(rest,points,rest.Length);
  suit.Polygon=points;
 }
}

