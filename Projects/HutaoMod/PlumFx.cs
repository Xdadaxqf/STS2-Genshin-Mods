using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using static System.MathF;
namespace HutaoMod;

internal sealed class PlumFx(string kind,Vector2 delta){
 internal readonly Node2D Layer=new(){Name="PlumCue",ZIndex=9};
 internal float Duration=>kind switch{"dance"=>1.52f,"spirit"=>.78f,"heal"=>.83f,"fall"=>.93f,"cut"=>.28f,"cleave"=>.45f,_=>.6f};
 float t;
 internal void Mount(Node parent,Vector2 origin){
  parent.AddChild(Layer);Layer.Position=origin;Layer.Draw+=Paint;
 }
 internal void Seek(float age){t=Math.Clamp(age/Duration,0,1);Layer.QueueRedraw();}
#if HU_TEST
 internal static readonly List<string> Cues=[];
#endif
 internal static void Emit(Creature source,string kind,Creature? enemy=null){
  #if HU_TEST
   Cues.Add(kind);
#endif
  try{
   if(NCombatRoom.Instance is not {} room||!room.IsInsideTree()||room.GetCreatureNode(source) is not {} actor)return;
   Vector2 Center(MegaCrit.Sts2.Core.Nodes.Combat.NCreature n)=>n.GetBottomOfHitbox().Lerp(n.GetTopOfHitbox(),.47f);
   var origin=Center(actor);var end=enemy!=null&&room.GetCreatureNode(enemy) is {} target?Center(target):origin;
   var fx=new PlumFx(kind,end-origin);fx.Mount(room,Vector2.Zero);fx.Layer.GlobalPosition=origin;
   var tween=fx.Layer.CreateTween();
   tween.TweenMethod(Callable.From<float>(fx.Seek),0f,fx.Duration,fx.Duration).SetDelay(kind=="fall"?.42f:0);
   tween.TweenCallback(Callable.From(fx.Layer.QueueFree));
  }catch(Exception e){GD.PrintErr("[HutaoMod] effect "+kind+": "+e.Message);}
 }
 static readonly Color red=new("ee3040"),amber=new("ff9534"),cream=new("fff4c8"),ink=new("522137"),mint=new("86ffcd");
 static Vector2 Axis(float a)=>new(Cos(a),Sin(a));
 static Color Fade(Color color,float k)=>new(color,Math.Clamp(k,0,1));
 void Halo(Vector2 p,float r,Color color,float k){
  for(int j=1;j<=6;j++)Layer.DrawCircle(p,r*j/6,Fade(color,k*(7-j)*.038f));
 }
 void Spark(Vector2 p,float size,Color color){
  Layer.DrawColoredPolygon([p+new Vector2(0,-size),p+new Vector2(size*.2f,-size*.2f),p+new Vector2(size*.7f,0),p+new Vector2(size*.2f,size*.2f),p+new Vector2(0,size),p+new Vector2(-size*.2f,size*.2f),p+new Vector2(-size*.7f,0),p+new Vector2(-size*.2f,-size*.2f)],color);
 }
 void Petal(Vector2 p,float angle,float len,float width,Color c){
  var u=Axis(angle)*len;var v=Axis(angle+PI/2)*width;
  Layer.DrawColoredPolygon([p,p+u*.36f-v*.75f,p+u*.78f-v,p+u-v*.45f,p+u*.93f,p+u+v*.45f,p+u*.78f+v,p+u*.36f+v*.75f],c);
 }
 void Butterfly(Vector2 p,float angle,float scale,float k){
  Halo(p,32*scale,amber,k);
  foreach(int side in new[]{-1,1}){
   float a=angle+side*(.55f+.45f*Sin(t*58+angle));
   Petal(p,a,18*scale,5*scale,Fade(amber,k));
   Petal(p,a,14*scale,3*scale,Fade(cream,k));
   Petal(p,a+side*1.42f,10*scale,4*scale,Fade(red,k));
  }
  Layer.DrawLine(p-Axis(angle)*6*scale,p+Axis(angle)*5*scale,Fade(cream,k),2,true);
 }
 void Ghost(Vector2 p,float k){
  Halo(p,58,amber,k);
  var pts=new List<Vector2>();
  for(int i=0;i<=20;i++)pts.Add(p+Axis(PI+i*PI/20)*24);
  pts.AddRange([p+new Vector2(22,12),p+new Vector2(14,23),p+new Vector2(-3,30),p+new Vector2(-22,29),p+new Vector2(-40,17+6*Sin(t*20)),p+new Vector2(-27,17),p+new Vector2(-24,10)]);
  Layer.DrawColoredPolygon(pts.ToArray(),Fade(cream,k));
  pts.Add(pts[0]);Layer.DrawPolyline(pts.ToArray(),Fade(amber,k),2,true);
  foreach(int sign in new[]{-1,1}){
   Layer.DrawLine(p+new Vector2(4+sign*9,-6),p+new Vector2(4+sign*9,-2),Fade(ink,k),3.3f,true);
   Layer.DrawCircle(p+new Vector2(4+sign*14,3),3,Fade(red,.49f*k));
  }
  Layer.DrawArc(p+new Vector2(4,3),5,0,PI,12,Fade(ink,k),2,true);
 }
 void Paint(){
  if(t<=0||t>=1)return;
  float k=Min(1,Min(t*9,(1-t)*4)),s=Sin(PI*t);
  if(kind is "shore" or "ember"){
   bool danger=kind=="ember";
   int count=danger?10:5;
   for(int i=0;i<count;i++){
    float a=i*Tau/count+t*2;
    var p=new Vector2(Cos(a)*98,Sin(a)*46+64-t*120);
    if(danger){Halo(p,30,red,k);Petal(p,a-1.5f,30,8,Fade(red,k));Spark(p,8,Fade(cream,k));}
    else Butterfly(p,a,.85f,k);
   }
  }else if(kind=="dance"){
   for(int i=0;i<5;i++){
    float a=t*7.6f+i*Tau/5;
    Vector2 Orbit(float q)=>new(119*Cos(q),57*Sin(q)-92*t+38-24*Cos(q));
    for(int j=1;j<=12;j++)Layer.DrawCircle(Orbit(a-j*.048f),2.6f-j*.13f,Fade(amber,k*(13-j)/18));
    Butterfly(Orbit(a),-1.55f+.68f*Sin(a),.93f+.3f*Sin(a),k*(.78f+.22f*Sin(a)));
   }
  }else if(kind is "mark" or "fall" or "burn"){
   bool fall=kind=="fall",burn=kind=="burn";
   float r=burn?19+8*s:25+6*Sin(t*PI*1.6f);
   Halo(Vector2.Zero,62,red,k);
   for(int i=0;i<5;i++){
    float a=i*Tau/5-1.57f+.35f*(t-1);
    var p=fall?Axis(a)*(12+48*t)+new Vector2(16*Sin(i+t*5),97*t*t):Axis(a)*((1-t)*(1-t)*12);
    float q=a+(fall?t*4:0);
    Petal(p,q,r,11,Fade(red,k));Petal(p,q,r*.7f,6,Fade(amber,k));
    Layer.DrawLine(p,p+Axis(q)*r*.56f,Fade(cream,k),1.6f,true);
   }
   if(!fall)Layer.DrawCircle(Vector2.Zero,5,Fade(cream,k));
   if(burn)for(int j=0;j<13;j++){
    float f=(t+j*.31f)%1;
    var p=new Vector2(34*Sin(j*7+f),30-f*96);
    Petal(p,-1.57f+.24f*Cos(j+t*9),12+21*f,6,Fade(j%2==0?amber:red,k*(1-f)));
    Spark(p,5,Fade(cream,k*(1-f)));
   }
  }else if(kind=="spirit"){
   float f=Math.Clamp(t/.53f,0,1);
   Vector2 Path(float u)=>delta*u+new Vector2(0,-65*Sin(PI*u));
   for(int i=1;i<=14;i++)Layer.DrawCircle(Path(Max(0,f-i*.026f)),15-i,Fade(amber,k*.24f));
   if(t<.65f)Ghost(Path(f),k*Min(1,(.65f-t)*8));
   if(t>.47f)for(int j=0;j<10;j++)Spark(delta+Axis(j*Tau/10)*((t-.47f)*144),8,Fade(cream,k));
  }else if(kind=="heal"){
   for(int i=0;i<9;i++){
    float a=i*2.4f+t*3;var p=new Vector2(68*Cos(a),78+31*Sin(a)-178*t);
    Halo(p,22,mint,k);Spark(p,6+i%3*3,Fade(i%2==0?mint:cream,k));
   }
   Layer.DrawArc(Vector2.Zero,40+39*t,0,Tau,64,Fade(mint,k*.52f),2,true);
  }else{
   var u=Axis(kind=="cut"?-.65f:.82f)*(kind=="cut"?78:119);
   var v=u.Orthogonal()*.085f;var tip=delta+u*(Min(1,t*4)-.45f)*2;
   Layer.DrawColoredPolygon([delta-u,delta+v,tip,delta-v],Fade(red,k));
   Layer.DrawLine(delta-u*.84f,tip,Fade(cream,k),3.4f,true);
   for(int j=0;j<8;j++)Spark(delta+Axis(j*2.4f)*t*72,6,Fade(amber,k));
  }
 }
}


