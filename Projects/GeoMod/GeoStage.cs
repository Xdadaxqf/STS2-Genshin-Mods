using Godot;
using static System.MathF;
namespace GeoMod;

// Coordinates are relative to the feet. A single canvas item batches each cue.
internal sealed partial class GeoStage {
 internal readonly Node2D Layer=new(){Name="AmberCue",ZIndex=10};
 readonly bool lite;
 readonly string kind;
 readonly Vector2 goal;
 internal readonly float Seconds;
 float t;
 static readonly Color Sun=new("eaae46"),Core=new("ffe5a4"),Fire=new("ef862b"),Stone=new("38252c"),Ink=new("231924");
 public GeoStage(string cue,Vector2 impact,bool low=false,int count=1,bool upgraded=false){
  hits=count;plus=upgraded;
  kind=cue;goal=impact;lite=low;
  Seconds=cue switch{"dust"=>1.45f,"meteor"=>1.78f,"finisher"=>.57f,"pillar"=>1.27f,"jade"=>1.16f,"crown"=>1.22f,"spear"=>.56f,_=>.72f};
  Layer.Draw+=Paint;
 }
 public void Update(float seconds){t=seconds;Layer.QueueRedraw();}
 public void Start(float speed,float delay=0){
  var tween=Layer.CreateTween();
  tween.TweenMethod(Callable.From<float>(Update),0f,Seconds,Seconds/speed).SetDelay(delay/speed);
  tween.TweenCallback(Callable.From(Layer.QueueFree));
 }
 static float Sat(float v)=>Math.Clamp(v,0,1);
 static float Out(float v)=>1-Pow(1-Sat(v),3);
 static Color Fade(Color c,float a)=>new(c,Sat(a));
 static Vector2 V(float x,float y)=>new(x,y);
 void Fill(Color c,params Vector2[] pts){
  Layer.DrawColoredPolygon(pts,c);
  if(!lite&&c.A>.4f)for(int i=0;i<pts.Length;i++)Layer.DrawLine(pts[i],pts[(i+1)%pts.Length],Fade(Ink,.84f*c.A),2.2f,true);
 }
 void Slash(Vector2 tip,Vector2 axis,float k){
  var side=axis.Orthogonal();
  var tail=tip-axis*193+side*23;
  Fill(Fade(Ink,k),tail,tip-axis*78-side*10,tip+axis*13,tip-axis*70+side*11);
  Fill(Fade(Sun,k),tail,tip-axis*71-side*7,tip+axis*10,tip-axis*72+side*6);
  Layer.DrawLine(tip-axis*98+side*1.5f,tip,Fade(Core,k),4,true);
  if(!lite)Layer.DrawLine(tail+side*7,tip-axis*50+side*14,Fade(Sun,k*.85f),2,true);
 }
 void Beam(Vector2 a,Vector2 b,float width,float alpha=1){
  if(alpha<=0||a.DistanceSquaredTo(b)<.0001f)return;
  if(!lite)Layer.DrawLine(a,b,Fade(Ink,.62f*alpha),width*2+2,true);
  Layer.DrawLine(a,b,Fade(Sun,.92f*alpha),width*2,true);
  Layer.DrawLine(a,b,Fade(Core,alpha),width,true);
 }
 void Glow(Vector2 p,float radius,float a){
  if(lite||a<=0)return;
  for(int i=1;i<=10;i++)Layer.DrawCircle(p,radius*i*.1f,Fade(i<4?Core:Sun,a*(11-i)*.009f));
 }
 void Diamond(Vector2 pos,float size,float alpha){
  Vector2 x=V(size,0),y=V(0,size);
  Beam(pos-x,pos-y,2,alpha);Beam(pos-y,pos+x,2,alpha);
  Beam(pos+x,pos+y,2,alpha);Beam(pos+y,pos-x,2,alpha);
  Fill(Fade(Core,alpha),pos-x*.49f,pos-y*.49f,pos+x*.49f,pos+y*.49f);
 }
 void Debris(Vector2 p,float u,float radius){
  if(u<=0||u>=1)return;
  for(int i=0;i<(lite?9:29);i++){
   float ang=2.39996f*i,r=radius*(.55f+.45f*Sin(i*29.6f));
   var point=p+V(Cos(ang)*r*u,-r*(.65f+.38f*Sin(ang))*4*u*(1-u)+28*u*Sin(ang));
   Vector2 x=Vector2.Right.Rotated(ang+u*5)*(3+i%8),y=x.Orthogonal()*.69f;
   Fill(Fade(i%3==0?Sun:Stone,1-u*u),point-x,point-y,point+x,point+y);
   Beam(point-x,point-y,1,1-u);
  }
 }
 void Wave(Vector2 p,float u,float radius){
  if(u<=0||u>=1)return;
  var x=V(radius*Out(u),0);var y=V(0,radius*.16f*Out(u));float a=1-u*u;
  Beam(p-x,p-y,3,a);Beam(p-y,p+x,3,a);Beam(p+x,p+y,3,a);Beam(p+y,p-x,3,a);
 }
 void Pillar(Vector2 p,float u){
  float k=Out(u*4.4f),a=Sat((1-u)*3.6f);
  if(k<=.002f||u>=1)return;
  Vector2 h=V(0,-300*k),l=V(-39,-15),r=V(35,-12);
  Fill(Fade(Stone,a),p,p+l,p+l+h,p+h);
  Fill(Fade(new("814324"),a),p,p+h,p+r+h,p+r);
  Fill(Fade(Sun,a),p+h,p+h+l,p+h+l+r,p+h+r);
  Beam(p,p+h,2,a);Beam(p+l,p+l+h,3,a);Beam(p+r,p+r+h,2,a);
  if(k>.36f){
   for(int i=0;i<4;i++){
    var q=p+h*(.16f+.21f*i);var b=i%2==0?l:r;
    Beam(q,q+b*.7f+V(0,11),2,a);Beam(q+b*.7f+V(0,11),q+b*.7f-V(0,24),2,a);
   }
   Glow(p+h*.79f,62,a);Diamond(p+h*.79f,23,a);
  }
  Wave(p,u*1.45f,285);Wave(p,(u-.34f)*1.65f,285);Debris(p,u*1.35f,130);
 }
 void Paint(){
  float u=Sat(t/Seconds);
  if(u<=0||u>=1)return;
  switch(kind){
   case "dust":
    for(int i=0;i<26;i++){
     float f=Sat(1.35f*u-.013f*i),a=Sin(PI*f);
     if(a<=0)continue;
     float x=(i%2==0?-1:1)*(26+(112+36*Sin(i*4))*Out(f));
     var pt=V(x,-5-(28+52*Abs(Cos(i*2.7f)))*f*f+8*Sin(i+4*f));
     for(int j=1;j<=5;j++)Layer.DrawCircle(pt,(9+20*f)*j*.28f,Fade(new Color("dbb17d"),.035f*a));
    }
    break;
   case "meteor":ImpactArt();break;
   case "finisher":Finisher(u);break;
   case "pillar":Pillar(V(-132,0),u);break;
   case "jade":Wave(Vector2.Zero,u,180);break;
   case "pulse":Wave(Vector2.Zero,u,355);Wave(Vector2.Zero,(u-.22f)*1.3f,285);break;
   case "break":Debris(V(0,-94),u,180);break;
   case "crown":Wave(Vector2.Zero,u,395);Wave(Vector2.Zero,(u-.3f)*1.6f,310);Debris(Vector2.Zero,u,172);break;
   default:PlayArt(u);break;
  }
 }
}

