using Godot;
using static System.MathF;
namespace RaidenMod;

// Bind coordinates are in the 1024 x 1536 source texture, before combat scaling.
internal sealed class EiRig {
 const int Cols=64,Rows=96;
 const int Count=(Cols+1)*(Rows+1);
 readonly Skeleton2D skeleton=new(){Name="Skeleton"};
 readonly Polygon2D skin=new(){Name="Silk",Skeleton=new NodePath("../Skeleton")};
 readonly List<Joint> joints=[];
 readonly record struct Bind(string Name,int Parent,float X,float Y,float Length,float Lag,float Rate,float Phase,float Swing,float Drag);
 static readonly Bind[] map=[
  new("Anchor",-1,0,0,1,0,0,0,0,0),
  new("BraidRoot",0,476,254,143,0,1.75f,0,1.1f,1.1f),
  new("BraidUpper",1,351,342,145,.07f,1.75f,.45f,1.5f,1.8f),
  new("BraidMid",2,211,386,133,.13f,1.75f,.94f,1.85f,2.5f),
  new("BraidLower",3,104,464,124,.19f,1.75f,1.38f,2.6f,3.1f),
  new("BraidTie",4,89,583,57,.24f,1.75f,1.83f,3.2f,3.9f),
  new("BraidTip",5,114,627,109,.29f,2.16f,2.3f,5f,5.8f),
  new("Temple",0,686,166,56,.02f,2.62f,1.2f,1.65f,3),
  new("TempleTip",7,693,222,65,.08f,2.62f,1.85f,2.35f,3.4f),
  new("LooseHair",0,461,200,103,.08f,2.34f,.4f,1.95f,2.4f),
  new("NearSleeve",0,461,495,206,.02f,1.95f,1.52f,1.25f,1.45f),
  new("NearFold",10,269,632,194,.1f,1.95f,2.18f,1.95f,2.1f),
  new("NearHem",11,144,795,229,.17f,1.95f,2.82f,2.4f,2.8f),
  new("FarSleeve",0,848,435,124,.05f,2.12f,3.55f,1.4f,-1.5f),
  new("FarFold",13,848,564,123,.12f,2.12f,4.17f,1.8f,-2.1f),
  new("FarHem",14,823,681,137,.2f,2.12f,4.85f,2.75f,-3.1f)
 ];
 sealed class Joint(Bone2D bone,string path){
  public readonly Bone2D Bone=bone;
  public readonly string Path=path;
  public float Angle,Speed;
 }
 static float Smooth(float x,float a,float b){
  float f=Math.Clamp((x-a)/(b-a),0,1);return f*f*(3-2*f);
 }
 // Blend only adjacent joints; unassigned weight always belongs to Anchor.
 static float[][] MakeWeights(){
  var w=map.Select(_=>new float[Count]).ToArray();
  for(int k=0;k<Count;k++){
   float x=k%(Cols+1)*16,y=k/(Cols+1)*16,free=1;
   void Link(int a,int b,float f,float mask){
    float v=Min(free,Math.Clamp(mask,0,1));if(v<=0)return;
    w[a][k]+=v*(1-f);w[b][k]+=v*f;free-=v;
   }
   if(x>641&&x<744&&y<312){
    float side=Smooth(x,676,699)*Smooth(y,148,194)*Smooth(y,304,269);
    Link(7,8,Smooth(y,196,260),side);
   }
   if(x<492&&y<300){
    float loose=Smooth(x,484,395)*Smooth(y,280,230);
    Link(9,9,0,loose);
   }
   // The space between the plait and the silk ribbon narrows near the knot.
   float edge=x<180?774-Max(0,x-85)*.73f:x<216?705-(x-180)*7.64f:430-(x-216)*.11f;
   float braid=Smooth(x,493,393)*Smooth(y,edge+7,edge-25);
   if(x>107 && y>490 && y<622)braid*=Smooth(x,155,107);
   if(x>264)Link(1,2,Smooth(x,415,264),braid);
   else if(x>153)Link(2,3,Smooth(x,264,153),braid);
   else if(y<516)Link(3,4,Smooth(y,411,516),braid);
   else if(y<604)Link(4,5,Smooth(y,516,604),braid);
   else Link(5,6,Smooth(y,604,672),braid);
   // Near sleeve. The lower skirt, whose top edge runs diagonally, stays fixed.
   float left=Smooth(x,451,233)*Smooth(y,503,638)*Smooth(x,318,254)
    *Smooth(y,1144-.90f*x,1055-.90f*x);
   left*=1-(1-Smooth(x,148,219))*(1-Smooth(y,787-.47f*x,838-.47f*x));
   if(y<721)Link(10,11,Smooth(y,553,721),left);
   else Link(11,12,Smooth(y,721,953),left);
   float right=Smooth(x,753,810)*Smooth(y,406,528)*Smooth(y,855,788);
   if(y<620)Link(13,14,Smooth(y,480,620),right);
   else Link(14,15,Smooth(y,620,792),right);
   w[0][k]=free;
  }
  return w;
 }
 static readonly float[][] weights=MakeWeights();
 public static void Attach(Node2D body){
  var rig=new EiRig();
  var root=new Node2D{Name="Raiden",Scale=Vector2.One*.224f,Position=new Vector2(-25,-172)-new Vector2(512,768)*.224f};
  body.AddChild(root);root.AddChild(rig.skeleton);
  rig.BindMesh(root);
  root.TreeEntered+=()=>{
   float last=0;
   root.CreateTween().SetLoops().TweenMethod(Callable.From<float>(time=>{
    float dt=time>=last?time-last:time;last=time;
    if(root.Visible)rig.Step(Min(dt,.0667f));
   }),0f,120f,120);
  };
  root.SetMeta("wind",Callable.From<string>(rig.Cue));
 }
 void BindMesh(Node2D root){
  foreach(var b in map){
   var delta=new Vector2(b.X,b.Y);
   Node parent=skeleton;string path=b.Name;
   if(b.Parent>=0){
    var p=map[b.Parent];delta-=new Vector2(p.X,p.Y);
    parent=joints[b.Parent].Bone;path=joints[b.Parent].Path+"/"+b.Name;
   }
   var bone=new Bone2D{Name=b.Name,Position=delta,Rest=new Transform2D(0,delta)};
   bone.SetAutocalculateLengthAndAngle(false);bone.SetLength(b.Length);
   parent.AddChild(bone);joints.Add(new Joint(bone,path));
  }
  var uv=new Vector2[Count];var cells=new Godot.Collections.Array<int[]>();
  for(int i=0;i<Count;i++){
   int x=i%(Cols+1),y=i/(Cols+1);uv[i]=new Vector2(x*16,y*16);
   if(x<Cols&&y<Rows)cells.Add([i,i+1,i+Cols+2,i+Cols+1]);
  }
  skin.Texture=ResourceLoader.Load<Texture2D>("res://RaidenMod/Ei.ctex");
  skin.TextureFilter=CanvasItem.TextureFilterEnum.Linear;
  skin.Polygon=uv;skin.UV=uv;skin.Polygons=(Godot.Collections.Array)cells;
  for(int i=0;i<joints.Count;i++)skin.AddBone(new NodePath(joints[i].Path),weights[i]);
  root.AddChild(skin);
 }
 float time,age=10,force,life=1;
 bool dead;
 void Cue(string action){
  if(action=="Dead")dead=true;
  else if(action=="Revive")dead=false;
  if(action=="Idle")return;
  age=0;
  force=action switch{"Attack"=>1.25f,"Cast"=>.8f,"PowerUp"=>1.12f,"Hurt"=>-1.15f,"Victory"=>.58f,"Revive"=>.9f,_=>0};
 }
 void Step(float dt){
  if(dt<=0)return;
  int steps=(int)Ceiling(dt*120);float h=dt/steps;
  for(int step=0;step<steps;step++){
   time+=h;age+=h;life=Mathf.MoveToward(life,dead?0:1,h*2);
   for(int i=1;i<joints.Count;i++){
    var j=joints[i];var b=map[i];float t=age-b.Lag;
    float wave=Sin(time*b.Rate-b.Phase)+.22f*Sin(3.67f*time-b.Phase*1.3f);
    float impulse=t<=0?0:force*Sin(t*11)*Exp(-4*t);
    float gain=i is >=1 and <=5?.61f:i is 11 or 12?.78f:1;
    float goal=life*gain*(b.Swing*wave+b.Drag*impulse);
    float frequency=22-24*b.Lag;
    j.Speed+=h*(frequency*frequency*(goal-j.Angle)-1.55f*frequency*j.Speed);
    j.Angle+=h*j.Speed;
   }
  }
  for(int i=1;i<joints.Count;i++)joints[i].Bone.RotationDegrees=joints[i].Angle;
 }
}



