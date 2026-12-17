using Godot;
using static System.MathF;
namespace GeoMod;

internal sealed partial class SovereignRig {
 readonly Node2D ward=new(){Name="JadeAura",ZIndex=2};
 float open,flash,phase,fracture=1;
 decimal shield;
 internal static void Guard(Node? visual,decimal amount,bool hit=false){
  if(visual!=null&&rigs.TryGetValue(visual,out var rig))rig.ChangeShield(amount,hit);
 }
 internal void ChangeShield(decimal amount,bool hit=false){
  if(amount<=0&&shield>0)fracture=0;
  if(amount>0&&shield<=0){phase=0;fracture=1;}
  if(hit&&amount>0)flash=1;
  shield=amount;
 }
 void AnimateWard(float dt){
  if(shield<=0&&open<=0&&fracture>=1){ward.Visible=false;return;}
  ward.Visible=true;
  open=Math.Clamp(open+dt*(shield>0?3.2f:-6f),0,1);
  phase=(phase+dt/3.8f)%1;
  flash=Max(0,flash-dt*2.75f);
  fracture=Min(1,fracture+dt*1.93f);
  ward.QueueRedraw();
 }
 void PaintWard(){
  // Slow expansion, then a longer softer exhale. Never restart on a top-up.
  float u=phase<.43f?phase/.43f:(1-phase)/.57f;
  float breath=.5f-.5f*Cos(PI*u);
  float alpha=(.24f+.42f*breath+.33f*flash)*Mathf.SmoothStep(0,1,open);
  float size=1+.043f*breath+.022f*flash;
  Color Gold(float a)=>new(1,.73f,.25f,Math.Clamp(a,0,1));
  Color Light(float a)=>new(1,.93f,.68f,Math.Clamp(a,0,1));
  foreach(int sign in new[]{-1,1}){
   var anchor=new Vector2(sign*(106+11*breath+5*flash+28*(1-open)),-144-4*breath);
   Vector2 P(float x,float y)=>anchor+new Vector2(x*sign,y)*size;
   void Edge(Vector2 a,Vector2 b,float strength=1){
    ward.DrawLine(a,b,Gold(alpha*.18f*strength),7,true);
    ward.DrawLine(a,b,Gold(alpha*.93f*strength),2.7f,true);
    ward.DrawLine(a,b,Light(alpha*strength),1.1f,true);
   }
   if(open>0){
    for(int k=0;k<5;k++){
     var n=1-k*.16f;
     ward.DrawColoredPolygon([P(-9*n,-123*n),P(24*n,-87*n),P(28*n,31*n),P(16*n,90*n),P(-8*n,119*n),P(-21*n,59*n),P(-21*n,-68*n)],Gold(alpha*(.049f+.04f*flash)));
    }
    for(int side=-1;side<=1;side+=2){
     Vector2 A(float x,float y)=>P(x,y*side);
     Edge(A(26,0),A(23,84));Edge(A(23,84),A(-9,123));
     Edge(A(-9,123),A(-15,103),.5f);
     Edge(A(-17,39),A(6,69));Edge(A(6,69),A(20,50));
     Edge(A(-12,30),A(6,53),.68f);Edge(A(6,53),A(16,40),.68f);
     Edge(A(-21,78),A(-21,51),.65f);
     ward.DrawColoredPolygon([A(-10,79),A(-5,86),A(-10,93),A(-15,86)],Light(alpha));
    }
    Edge(P(0,-23),P(15,0));Edge(P(15,0),P(0,23));Edge(P(0,23),P(-15,0));Edge(P(-15,0),P(0,-23));
    ward.DrawColoredPolygon([P(0,-12),P(8,0),P(0,12),P(-8,0)],Light(alpha));
    for(int j=0;j<6;j++){
     float f=(time*.26f+j*.617f)%1;
     Vector2 point=P(30+7*Sin(j+f*4),100-201*f);
     ward.DrawLine(point,point+Vector2.Up*4,Gold(alpha*Sin(PI*f)),2,true);
    }
   }
   if(fracture<1)for(int i=0;i<14;i++){
    float f=fracture;
    var p=P(f*(19+i*5),-98+15*i+119*f*f-54*f*Sin(i));
    var x=Vector2.Right.Rotated(i+f*5)*(4+i%4);var y=x.Orthogonal()*1.5f;
    ward.DrawColoredPolygon([p-x,p-y,p+x,p+y],Gold(.82f*(1-f)));
   }
  }
 }
}
