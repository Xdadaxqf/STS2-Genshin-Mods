using Godot;
using static System.MathF;

namespace GeoMod;
internal sealed partial class GeoStage{
 internal const float Impact=.80f;
 public Texture2D? Portrait;
 void Finisher(float u){
  if(Portrait==null)return;
  float a=Sat(u*6)*Sat((1-u)*4);
  float dx=-175*(1-Out(u*3))+178*Pow(Sat((u-.71f)/.29f),2);
  Vector2 c=V(120+dx,-276);
  // Sliding ink panel, clipped by angled gilded edges.
  Vector2[] Quad(float w,float h)=>[c+V(-w+37,-h),c+V(w+37,-h),c+V(w-37,h),c+V(-w-37,h)];
  var outer=Quad(202,75);
  Fill(Fade(Ink,.94f*a),outer);
  float v=.009f+.04f*u;
  Layer.DrawPolygon(Quad(183,65),new Color[]{Fade(Colors.White,a)},new Vector2[]{V(.18f,v),V(.97f,v),V(.82f,v+.49f),V(.03f,v+.49f)},Portrait);
  Beam(outer[0]-V(12,0),outer[1]+V(48,0),2,a);
  Beam(outer[2]+V(20,0),outer[3]-V(47,0),2,a);
  for(int i=0;i<7;i++)Diamond(c+V(-201+412*((u+i*.27f)%1),i%2==0?78:-78),4+i%3,a);
 }
 void ImpactArt(){
  float f=Sat(t/Impact),q=Sat((t-Impact)/(.97f));
  Vector2 ground=goal+V(0,91);
  if(f<1){
   float k=f*f*f;
   Vector2 c=ground-V(385,526)*(1-k)-V(0,132);
   float r=51+105*Pow(f,1.65f);
   Glow(c,r*2.4f,1);
   for(int i=0;i<(lite?6:19);i++){
    var offset=Unit(2.4f*i)*r*(.81f+.54f*Sin(31*i));
    var tip=c+offset;
    var tail=tip-V(150,212)*(.32f+.8f*f);
    Fill(Fade(Fire,.47f),tail,tip+V(-10,6),tip+V(10,-6));
    Beam(tail,tip,2+i%4,.9f);
   }
   GeoStar.Draw(Layer,c,r*1.14f,-1.6f+1.85f*f,f);
   Wave(ground,f*.91f,225);
   return;
  }
  float impact=Sat(1-q*5);
  if(q<.19f)GeoStar.Draw(Layer,ground-V(0,125-50*q),(157-255*q)*1.14f,.25f+q,1);
  var flash=ground-V(0,78);
  Glow(flash,389,2*impact);
  Layer.DrawCircle(flash,196*impact,Fade(Core,.8f*impact));
  for(int j=0;j<(lite?7:17);j++){
   float theta=-.14f-2.86f*j/(lite?6:16);
   var n=Unit(theta);var x=n.Orthogonal();
   var end=ground+n*(184+151*Abs(Sin(j*7)))*Out(q*5+.08f);
   float fade=Sat(1-q*1.75f);
   Fill(Fade(warmRock,fade),ground-x*24,ground+x*24,end);
   Beam(ground,end,2*(.4f+fade),fade);
  }
  Wave(ground,q,565);Wave(ground,(q-.1f)*1.2f,448);
  Debris(ground,q,329);
  for(int j=-5;j<=5;j++){
   float d=Sat(q*2-.055f*Abs(j));var p=ground+V(j*62*Out(d),-9-52*d);
   if(d>0)Layer.DrawCircle(p,(22+30*Abs(Cos(j)))*Out(d*3),Fade(Stone,.58f*(1-d)));
  }
 }
 static readonly Color warmRock=new("d65b1c");
}




