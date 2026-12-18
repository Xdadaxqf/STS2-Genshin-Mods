using Godot;
using static System.MathF;
namespace HutaoMod;

// Bind coordinates are in the 1070 x 1470 source texture, before combat scaling.
internal sealed class PlumRig {
 const int Cols=107,Rows=147;
 const int Count=(Cols+1)*(Rows+1);
 readonly Skeleton2D skeleton=new(){Name="Skeleton"};
 readonly Polygon2D skin=new(){Name="Silk",Skeleton=new NodePath("../Skeleton")};
 readonly List<Joint> joints=[];
 readonly record struct Bind(string Name,int Parent,float X,float Y,float Length,float Lag,float Rate,float Phase,float Swing,float Drag);
 static readonly Bind[] map=[
  new("Anchor",-1,0,0,1,0,0,0,0,0),
  new("Spine",0,450,555,260,0,2.1f,0,.63f,2.6f),
  new("Head",1,325,296,162,.02f,2.1f,.6f,.75f,-2),
  new("Shoulder",1,419,310,152,.015f,2.1f,.2f,.78f,-3.0f),
  new("Elbow",3,566,399,135,.04f,2.1f,.6f,1.2f,-4.5f),
  new("Wrist",4,703,454,98,.055f,2.1f,.9f,1.1f,-4),
  new("Ribbon",2,425,198,220,.055f,2.1f,.75f,1.05f,1.8f),
  new("RibbonEnd",6,700,251,258,.11f,2.1f,1.36f,2.4f,3),
  new("NearLock",2,246,322,173,.065f,2.1f,1.1f,1.65f,-2.8f),
  new("NearTip",8,81,540,150,.12f,2.1f,1.6f,2.65f,-3.2f),
  new("Coat",0,549,633,225,.05f,2.1f,.6f,.9f,2.6f),
  new("CoatTip",10,907,690,174,.125f,2.1f,1.46f,2.1f,3.7f),
  new("Blossom",2,432,111,98,.045f,2.3f,.5f,2.3f,5),
  new("Bow",2,412,129,106,.09f,2.7f,1.6f,2.7f,6),
  new("Tassel",11,821,791,87,.16f,2.55f,2,3.5f,7) ];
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
   float x=k%(Cols+1)*10,y=k/(Cols+1)*10;
   void Put(int a,int b,float f,int back,float mask){
    w[a][k]+=mask*(1-f);w[b][k]+=mask*f;w[back][k]+=1-mask;
   }
   // Pelvis and both legs are rigid. The hat and the hand touching it move with the head.
   // All blends change continuously across the sleeve / hair overlap.
   if(y>=570){
    if(x>660){
     Put(10,11,Smooth(y,650,755),0,Smooth(x,673,820)*Smooth(y,570,685));
     if(y>712&&y<820&&x<836){
      float tassel=Smooth(x,678,725)*(1-Smooth(x,772,826))*Smooth(y,712,750)*(1-Smooth(y,787,820));
      for(int z=0;z<12;z++)w[z][k]*=1-tassel;
      w[14][k]=tassel;
     }
    }
    else if(x<280)Put(8,9,Smooth(y,505,660),0,(1-Smooth(x,170,278))*(1-Smooth(y,700,770)));
    else w[0][k]=1;
    continue;
   }
   if(y<240&&x>=335&&x<=545){
    float rim=Smooth(x,335,391)*(1-Smooth(x,490,545));
    float flower=rim*(1-Smooth(y,48,118)),bow=rim*Smooth(y,130,175)*(1-Smooth(y,206,240));
    w[2][k]=1-flower-bow;w[12][k]=flower;w[13][k]=bow;continue;
   }
   if(x<282 && y>365){
    float f=(1-Smooth(x,170,278))*Smooth(y,365,484),spine=1-Smooth(y,430,554);
    Put(8,9,Smooth(y,505,660),0,f);w[1][k]=(1-f)*spine;w[0][k]-=w[1][k];continue;
   }
   if(x>450){
    float edge=282+.16f*(x-470)+188*Smooth(x,847,935);
    if(x>=865&&y>351)edge+=90*Smooth(x,865,930);
    float fall=1-Smooth(y,493+50*Smooth(x,830,905),563), hair=(1-Smooth(y,edge-36,edge+34))*Smooth(x,545,631)*fall;
    float arm=Max(0,Smooth(x,450,555)*fall-hair);
    float tip=Smooth(x,640,832);
    w[6][k]=hair*(1-tip);w[7][k]=hair*tip;
    int a=x<658?3:4;float f=a==3?Smooth(x,530,631):Smooth(x,663,747);
    w[a][k]=arm*(1-f);w[a+1][k]=arm*f;
    float left=1-hair-arm;
    if(y<335)Put(2,1,Smooth(y,254,335),0,left);
    else Put(1,0,Smooth(y,430,554),0,left);
    w[0][k]-=1-left;
    continue;
   }
   if(y<335)Put(2,1,Smooth(y,254,335),0,1);
   else Put(1,0,Smooth(y,430,554),0,1);
  }
  return w;
 } static readonly float[][] weights=MakeWeights();
 public static void Attach(Node2D body){
  var rig=new PlumRig();
  var root=new Node2D{Name="HuTao",Scale=new Vector2(-.222f,.222f),Position=new Vector2(112,-323)};
  body.AddChild(root);root.AddChild(rig.skeleton);
  rig.BindMesh(root);
#if HU_TEST
  if(System.Environment.GetEnvironmentVariable("HU_FRAMES")=="1"){
   root.SetMeta("tick",Callable.From<float>(rig.Step));
  }else
#endif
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
   int x=i%(Cols+1),y=i/(Cols+1);uv[i]=new Vector2(x*10,y*10);
   if(x<Cols&&y<Rows)cells.Add([i,i+1,i+Cols+2,i+Cols+1]);
  }
  skin.Texture=ResourceLoader.Load<Texture2D>("res://HutaoMod/Poster.ctex");
  skin.TextureFilter=CanvasItem.TextureFilterEnum.Linear;
  skin.Polygon=uv;skin.UV=uv;skin.Polygons=(Godot.Collections.Array)cells;
  for(int i=0;i<joints.Count;i++)skin.AddBone(new NodePath(joints[i].Path),weights[i]);
  root.AddChild(skin);
 }
 float[] carry=new float[map.Length];float time,age=10,force,life=1;
 string move="Idle";
 static float Beat(float t,float a,float peak,float end)=>Smooth(t,a,peak)*(1-Smooth(t,peak,end));
 float ActionAngle(int i,float t){
  float a=0,b=0;
  switch(move){
   case "Attack": a=Beat(t,0,.04f,.11f);b=Beat(t,.03f,.135f,.40f);break;
   case "Heavy": a=Beat(t,0,.14f,.265f);b=Beat(t,.145f,.275f,.625f);break;
   case "Hurt": a=Beat(t,0,.073f,.24f);b=Beat(t,.15f,.26f,.4f);break;
   case "Cast":case "PowerUp":a=Beat(t,0,.22f,.54f);b=Beat(t,.26f,.44f,.63f);break;
   default:return 0;
  }
  bool cast=move is "Cast" or "PowerUp",hurt=move=="Hurt";
  float strike=(a*.63f-b)*(move=="Heavy"?1.55f:1);
  return i switch{
   1=>cast?-1.5f*a:hurt?4*a-.7f*b:3.4f*strike,
   2=>cast?3*a-1.2f*b:hurt?-2*a:-1.9f*strike,
   3=>cast?-3.4f*a:hurt?2*a:-2.7f*strike,
   4=>cast?-3.6f*a+1.2f*b:hurt?2*a:2.2f*strike,
   5=>cast?4*a-2*b:hurt?-2*a:-3.5f*strike,
   _=>0};
 }
 bool dead;
 void Cue(string action){
  if(action=="Dead")dead=true;
  else if(action=="Revive")dead=false;
  if(action=="Idle")return;
  for(int i=1;i<joints.Count;i++)carry[i]=joints[i].Bone.RotationDegrees-joints[i].Angle;move=action;age=0;
  force=action switch{"Heavy"=>1.7f,"Attack"=>1.1f,"Cast"=>.8f,"PowerUp"=>1.12f,"Hurt"=>-1.15f,"Victory"=>.58f,"Revive"=>.9f,_=>0};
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
    float gain=i is 6 or 8?1.15f:1;
    float goal=life*(gain*b.Swing*wave+(i>5?b.Drag*impulse:0));
    float frequency=22-24*b.Lag;
    j.Speed+=h*(frequency*frequency*(goal-j.Angle)-1.55f*frequency*j.Speed);
    j.Angle+=h*j.Speed;
   }
  }
  for(int i=1;i<joints.Count;i++)joints[i].Bone.RotationDegrees=joints[i].Angle+life*ActionAngle(i,age)+carry[i]*(1-Smooth(age,0,.11f));
  joints[1].Bone.Position=new Vector2(450,555-3.2f*life*Sin(2.1f*time));
 }
}






