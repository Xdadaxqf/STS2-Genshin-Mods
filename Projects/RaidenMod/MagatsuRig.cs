using Godot;
namespace RaidenMod;

// Atlas coordinates belong to this form alone. All weights are rigid attachments.
internal sealed class MagatsuRig {
 static readonly Dictionary<string,Texture2D> cache=new();
 static Texture2D Sheet(string key){
  if(cache.TryGetValue(key,out var tex))return tex;
  using var stream=typeof(MagatsuRig).Assembly.GetManifestResourceStream("RaidenMod.Magatsu"+key+".png")!;
  byte[] bytes=new byte[stream.Length];stream.ReadExactly(bytes);
  using var img=new Image();
  if(img.LoadPngFromBuffer(bytes)!=Error.Ok)throw new InvalidDataException(key);
  img.GenerateMipmaps();
  return cache[key]=ImageTexture.CreateFromImage(img);
 }
 readonly Skeleton2D rig=new(){Name="Magatsu"};
 readonly Bone2D core,light,sword,elbow,grip;
 readonly List<(Bone2D upper,Bone2D fore,Bone2D hand,float rest)> arms=new();
 static Bone2D Joint(Node parent,string name,Vector2 offset,float scale=1){
  var b=new Bone2D{Name=name,Position=offset,Scale=Vector2.One*scale};
  b.SetAutocalculateLengthAndAngle(false);b.SetLength(40);
  b.Rest=b.Transform;parent.AddChild(b);return b;
 }
 static void Piece(Bone2D b,string sheet,Vector2 pivot,params Vector2[] uv){
  b.AddChild(new Polygon2D{Texture=Sheet(sheet),UV=uv,Polygon=uv.Select(v=>v-pivot).ToArray(),
    TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps});
 }
 void Arm(string name,Vector2 pos,float size,float rest,Vector2 a,Vector2 e,Vector2 w,int top,int bottom){
  var u=Joint(rig,name,pos,size);
  var f=Joint(u,"Elbow",e-a);
  var h=Joint(f,"Wrist",w-e);
  arms.Add((u,f,h,rest));
  Piece(u,"Arms",a,new(50,top),new(e.X+16,top),new(e.X+16,bottom),new(50,bottom));
  Piece(f,"Arms",e,new(e.X-28,top),new(w.X+13,top),new(w.X+13,bottom),new(e.X-28,bottom));
  if(name=="Seal")Piece(h,"Arms",w,new(889,0),new(1210,0),new(1210,310),new(889,310));
  else if(name=="Vajra")Piece(h,"Arms",w,new(890,460),new(967,310),new(1120,310),new(1120,960),new(1000,972),new(890,890));
  else Piece(h,"Arms",w,new(830,950),new(970,979),new(1035,977),new(1210,930),new(1210,1250),new(830,1250));
 }
 // Project the upright crest once. Its near edge is on screen left.
 static Polygon2D Crest(){
  var tex=Sheet("Light");
  const int strips=20, rows=24, stride=rows+1;
  var uv=new Vector2[stride*(strips+1)];
  var points=new Vector2[uv.Length];
  var faces=new Godot.Collections.Array<int[]>();
  const float yaw=Mathf.Pi/4, elevation=.23f;
  for(int i=0;i<=strips;i++){
   float u=tex.GetWidth()*i/(float)strips;
   float x=u-tex.GetWidth()*.5f, depth=x*Mathf.Sin(yaw);
   float perspective=1/(1+depth/1950);
   for(int j=0;j<=rows;j++){
    float v=j*tex.GetHeight()/(float)rows;
    uv[stride*i+j]=new(u,v);
    points[stride*i+j]=new Vector2(x*Mathf.Cos(yaw),v-720-depth*Mathf.Sin(elevation))*perspective;
    int k=stride*i+j;
    if(i<strips && j<rows)faces.Add([k,k+stride,k+stride+1,k+1]);
   }


  }
  return new Polygon2D{Texture=tex,UV=uv,Polygon=points,Polygons=(Godot.Collections.Array)faces,
   TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps};
 }
 MagatsuRig(){
  light=Joint(rig,"Crest",new(-43,-325),.145f);
  light.AddChild(Crest());
  Arm("Seal",new(17,-262),.165f,-.48f,new(190,283),new(630,366),new(913,218),0,440);
  Arm("Vajra",new(28,-235),.213f,-.18f,new(190,648),new(595,676),new(907,669),500,790);
  Arm("Offering",new(23,-210),.151f,.22f,new(184,1050),new(550,1172),new(853,1090),945,1253);
  var palms=Joint(rig,"Throne",new(-7,-59),.107f);
  palms.AddChild(new Sprite2D{Texture=Sheet("Palms"),Offset=new(88,88),TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps});
  core=Joint(rig,"Empress",new(-7,-59),.32f);
  Piece(core,"",new(382,864),new(0,0),new(665,0),new(665,750),new(525,890),new(0,890));
  sword=Joint(rig,"BladeArm",new(-53,-271),.52f);
  Piece(sword,"",new(816,774),new(540,928),new(759,662),new(911,679),new(911,1024),new(540,1024));
  elbow=Joint(sword,"Elbow",new(-208,211));
  Piece(elbow,"",new(608,985),new(552,965),new(643,965),new(651,1085),new(552,1085));
  grip=Joint(elbow,"SwordGrip",new(5,89));
  Piece(grip,"",new(613,1074),new(503,1094),new(571,1094),new(578,1063),new(1254,1063),new(1254,1220),new(514,1220));
  rig.SetMeta("wind",Callable.From<string>(Cue));

 }
 float time,age=2;
 string action="Idle";
 void Cue(string id){
  if(id=="Idle"||id==action&&age<.08f)return;
  action=id;age=0;
 }
 void Step(float dt){
  if(!rig.Visible)return;
  time+=dt;age+=dt;
  float s=Mathf.Sin(time*1.9f);
  float t=Math.Min(1,age/EiMotion.Times.GetValueOrDefault(action,.55f));
  float pulse=Mathf.Sin(Mathf.Pi*t);
  float cast=action is "Cast" or "PowerUp" or "Victory"?pulse:0;
  float hit=action=="Hurt"?pulse:0;
  float slash=action=="Attack"?Mathf.Sin(Mathf.Tau*t)*pulse:0;
  rig.Position=new(0,4*s-5*cast);
  core.Rotation=.036f*slash-.04f*hit;
  light.Modulate=new Color(1+cast*.3f,1,1,.89f+.1f*s);
  for(int i=0;i<arms.Count;i++){
   var (u,f,h,rest)=arms[i];
   float wave=Mathf.Sin(time*1.65f+i*1.6f);
   u.Rotation=rest+.03f*wave+(i-1)*.095f*cast+.045f*hit;
   f.Rotation=-.045f*Mathf.Cos(time*1.65f+i*1.6f)-.08f*cast;
   h.Rotation=.055f*wave+(i==1?.24f*slash:0);
  }
  sword.Rotation=.015f*s-.105f*slash+.06f*hit;
  elbow.Rotation=.024f*Mathf.Cos(time*1.9f)+.105f*slash;
  grip.Rotation=.11f-.014f*s-(slash>0?.72f:.16f)*slash-.16f*cast;
 }
 internal static void Switch(Node? root,bool active){
  if(root?.GetNodeOrNull<Node2D>("Visuals") is not {} body ||
     body.GetNodeOrNull<Node2D>("Raiden") is not {} normal ||
     body.GetNodeOrNull<Node2D>("Ring") is not {} ring)return;
  var form=body.GetNodeOrNull<Skeleton2D>("Magatsu");
  if(active && form==null){
   var model=new MagatsuRig();form=model.rig;body.AddChild(form);
   float last=0;
   form.CreateTween().SetLoops().TweenMethod(Callable.From<float>(v=>{
    model.Step(Math.Min(.0667f,v<last?v:v-last));last=v;
   }),0f,120f,120);
   model.Cue("PowerUp");model.Step(0);
  }
  if(form!=null)form.Visible=active;
  normal.Visible=ring.Visible=!active;
 }
 internal static void CueFor(Creature me,string id){
  var root=MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(me)?.Visuals;
  if(root?.GetNodeOrNull<Node2D>("Visuals/Magatsu") is {Visible:true} m)m.GetMeta("wind").AsCallable().Call(id);
 }
}




