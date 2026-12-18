using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
using static System.MathF;
namespace GeoMod;

public sealed partial class Warden {
 protected override NCreatureVisuals? TryCreateCreatureVisuals()=>SovereignRig.Create();
 protected override ModAnimStateMachine? SetupCustomCombatAnimationStateMachine(Node visualsRoot,CharacterModel character)
  =>SovereignRig.Bind(visualsRoot);
}

internal sealed partial class SovereignRig:IAnimationBackend {
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Node,SovereignRig> rigs=new();
 readonly NCreatureVisuals root=new(){Name="Zhongli"};
 readonly Node2D body=new(){Name="Visuals"};
 readonly Node2D hand=new(){Name="Palm"};
 readonly Node2D gem=new(){Name="GeoSeal"};
 float sealAngle;
 readonly Skin coat,hair,emperor,back;
 float facingAway;
 readonly Texture2D atlas;
 public Node OwnerNode=>root;
 public event Action<string>? Started,Completed,Interrupted;
 string action="Idle";
 (string id,bool repeat)? next;
 float elapsed,time;
 bool loop=true,done;
 static readonly Dictionary<string,float> durations=new(){
  ["Turn"]=1.32f,["Guard"]=.62f,["Idle"]=4,["Attack"]=.53f,["Cast"]=.82f,["Hurt"]=.4f,["Dead"]=1.15f,["Revive"]=.7f,["Victory"]=1.4f,["PowerUp"]=1.05f
 };
 public static NCreatureVisuals Create(){
  var rig=new SovereignRig();
  rigs.Add(rig.root,rig);
  return rig.root;
 }
 public static ModAnimStateMachine? Bind(Node node){
  if(!rigs.TryGetValue(node,out var rig))return null;
  var builder=ModAnimStateMachineBuilder.Create();
  builder.AddState("Idle",true).AsInitial();
  foreach(var id in durations.Keys){
   if(id!="Idle"){
    var scope=builder.AddState(id,false);
    if(id!="Dead")scope.WithNext("Idle");
   }
   builder.AddAnyState(id,id);
  }
  foreach(var pair in new[]{("Skill","Cast"),("Power","PowerUp"),("Hit","Hurt"),("Die","Dead"),("Death","Dead"),("Win","Victory")})
   builder.AddAnyState(pair.Item1,pair.Item2);
  return builder.Build(rig);
 }
 internal static void Signal(Node root,string id){
  if(rigs.TryGetValue(root,out var rig)){rig.Play(id,false);rig.Queue("Idle",true);}
 }
 public bool HasAnimation(string id)=>durations.ContainsKey(id);
 public void Queue(string id,bool repeat)=>next=(id,repeat);
 public void Play(string id,bool repeat){
  if(!HasAnimation(id)||(action=="Dead"&&id!="Revive"))return;
  if(!done&&elapsed>0)Interrupted?.Invoke(action);
  next=null;action=id;loop=repeat;elapsed=0;done=false;Started?.Invoke(id);
 }
 public void Stop(){next=null;done=true;}
 void Part(Node node){root.AddChild(node);node.Owner=root;node.UniqueNameInOwner=true;}
 SovereignRig(){
  atlas=ResourceLoader.Load<Texture2D>("res://GeoMod/Zhongli.ctex");
  Part(body);
  Part(new Control{Name="Bounds",Size=new(246,344),Position=new(-123,-344),MouseFilter=Control.MouseFilterEnum.Ignore});
  Part(new Marker2D{Name="IntentPos",Position=new(0,-369)});
  Part(new Marker2D{Name="CenterPos",Position=new(0,-176)});
  Part(new Marker2D{Name="TalkPos",Position=new(40,-302)});
  Part(new Marker2D{Name="OrbPos",Position=new(-100,-270)});
  Part(new Control{Name="FormVfx",MouseFilter=Control.MouseFilterEnum.Ignore});
  body.Scale=Vector2.One*.273f;
  body.TextureFilter=CanvasItem.TextureFilterEnum.Linear;
  PrepareCrown();
  hair=new Skin(body,atlas,"Ponytail",new Rect2(761,420,470,735),7,18);
  body.AddChild(hand);
  hand.AddChild(new Sprite2D{Texture=atlas,RegionEnabled=true,RegionRect=new Rect2(755,97,470,316),Centered=false,Position=new(-63,-95)});
  coat=new Skin(body,atlas,"Coat",new Rect2(0,0,743,1254),18,24);
  hair.Material=mantle;coat.Material=mantle;
  emperor=new Skin(body,ResourceLoader.Load<Texture2D>("res://GeoMod/Emperor.ctex"),"Emperor",new Rect2(0,0,986,1596),22,30);
  emperor.Material=royal;
  back=new Skin(body,ResourceLoader.Load<Texture2D>("res://GeoMod/Back.ctex"),"Back",new Rect2(0,0,976,1612),18,24);
  Materials();

  hand.AddChild(gem);
  gem.Draw+=()=>GeoStar.Draw(gem,Vector2.Zero,92,.31f*Sin(sealAngle*2),.5f-.5f*Cos(time*1.65f));
  root.AddChild(ward);ward.Draw+=PaintWard;ward.Visible=false;
  Pose();
  root.TreeEntered+=()=>{
   float last=0;
   var tw=root.CreateTween().SetLoops();
   tw.TweenMethod(Callable.From<float>(v=>{
    float dt=v>=last?v-last:v;last=v;if(!Manual)Step(Math.Min(.08f,dt));
   }),0f,120f,120);
  };
 }
 internal bool Manual {get;set;}
 internal void Step(float delta){
  time+=delta;
  facingAway=Mathf.MoveToward(facingAway,action=="Turn"&&(form==null||empowered)&&elapsed<1.03f?1:0,delta*4.2f);
  Ascend(delta);
  Wind(delta);
  if(form!=null)formAlpha=Mathf.MoveToward(formAlpha,1,delta*8);
  AnimateWard(delta);
  if(!done){
   elapsed+=delta;
   if(elapsed>=durations[action]){
    done=!loop;elapsed=loop?0:durations[action];Completed?.Invoke(action);
    if(next is {} q){next=null;Play(q.id,q.repeat);}
   }
  }
  Pose();
 }
 void Pose(){
  float t=time,p=Math.Clamp(elapsed/durations[action],0,1);
  float breath=Sin(t*1.57f),swing=Sin(PI*p);
  float attack=action=="Attack"?Pow(swing,3):0;
  float cast=action is "Cast" or "PowerUp" or "Victory"?swing:0;
  float hurt=action=="Hurt"?swing*(1-p)*1.7f:0;
  float fall=action=="Dead"?p:action=="Revive"?(1-p)*(1-p):0;
  float lean=.005f*breath+.154f*attack-.049f*hurt-.022f*cast;
  var hip=new Vector2(492,556);
  var origin=new Vector2(475,1245);
  Vector2 Upper(Vector2 v)=>hip+(v-hip).Rotated(lean)+new Vector2(0,-6*breath-6*cast+12*hurt);
  Morph(fall,t,lean);
  float facing=Mathf.SmoothStep(0,1,facingAway);
  PoseForm(breath,attack,cast,hurt,action=="Guard"?swing:0,(1-facing)*formAlpha);
  emperor.Alpha=1-facing;
  coat.Alpha=hair.Alpha=(1-facing)*(1-formAlpha);
  hand.Modulate=new Color(hand.Modulate,hand.Modulate.A*(1-facing)*(1-formAlpha));
  back.Alpha=facing*(1-Mathf.SmoothStep(0,.24f,fall));
  if(facing>0)back.Update(v=>(v-new Vector2(482,1580))*.789f+Vector2.Up*6*Sin(t*2)*Mathf.SmoothStep(0,750,1540-v.Y));
  if(action=="Guard"&&p<.5f)flash=Max(flash,swing);
  body.Modulate=new Color(1,1-.42f*hurt,1-.55f*hurt,1-Mathf.SmoothStep(.93f,1,fall));
  // Waist-weighted skeleton: boots are fixed, only loose panels follow the wind.
  coat.Update(v=>{
   float weight=1-Mathf.SmoothStep(430,785,v.Y);
   // Keep the entire grid cell touching the viewer-left boot fixed, including the toe.
   float edge=420-132*Mathf.SmoothStep(650,940,v.Y);
   float hem=Mathf.SmoothStep(490,1020,v.Y)*(1-Mathf.SmoothStep(205,edge,v.X));
   return v.Lerp(Upper(v),weight)-origin+new Vector2(8*Sin(t*2-v.Y*.004f)-ascended*35,19*Sin(t*2.3f+v.X*.007f)-27*cast+ascended*(-128+59*Sin(t*3-v.X*.011f))-54*burst)*hem;
  });
  // Integrate the tangent of each successive hair segment from its attachment point.
  var anchor=Upper(new(443,155))-origin;
  Vector2[] joints=new Vector2[19];joints[0]=anchor;
  for(int j=1;j<=18;j++)joints[j]=joints[j-1]+Vector2.Down.Rotated(HairAngle(j-.5f))*31.85f;
  float HairAngle(float j)=>.46f+ascended*(.29f+.13f*Sin(3*t-j*.31f))+.21f*burst+.105f*Sin(2.4f*t-j*.23f)+.09f*cast+.13f*attack;
  hair.Update(v=>{
   float k=(v.Y-496)/40.83333f;
   int j=Math.Clamp((int)MathF.Round(k),0,18);
   return joints[j]+new Vector2((v.X-1150)*.78f,(k-j)*31.85f).Rotated(HairAngle(k));
  });
  hand.Position=Upper(new(560,279))-origin;
  hand.Scale=Vector2.One*.85f;
  hand.Rotation=-.12f+.027f*Sin(t*1.57f-.55f)-.12f*ascended-.31f*cast+attack*(1.36f*p-.65f)+.16f*hurt;
  gem.Position=new Vector2(294,-179+24*Sin(1.52f*t)-36*cast-80*attack);
  gem.Scale=Vector2.One*(.91f+.23f*ascended+.06f*Sin(3*t)+.26f*cast+.16f*attack);
  sealAngle=.64f+t*.47f+attack*.67f+cast*.48f;
  gem.Modulate=Colors.White*(.91f-.09f*Cos(time*1.65f));
  gem.QueueRedraw();
 }
 internal sealed class Skin {
  readonly Polygon2D node;
  readonly Vector2[] rest,vertices;
  public Skin(Node parent,Texture2D atlas,string name,Rect2 rect,int cols,int rows){
   node=new Polygon2D{Name=name,Texture=atlas};
   parent.AddChild(node);
   rest=new Vector2[(cols+1)*(rows+1)];vertices=new Vector2[rest.Length];
   var polys=new Godot.Collections.Array<int[]>();
   for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
    int k=j*(cols+1)+i;
    rest[k]=rect.Position+rect.Size*new Vector2((float)i/cols,(float)j/rows);
    if(i<cols&&j<rows)polys.Add([k,k+1,k+cols+2,k+cols+1]);
   }
   node.Polygon=rest;node.UV=rest;node.Polygons=(Godot.Collections.Array)polys;
  }
  public Vector2 Dimensions=>node.Texture.GetSize();
  public void Release()=>node.QueueFree();
  public float Alpha{set{node.Visible=value>.001f;node.Modulate=new Color(1,1,1,value);}}
  public Material Material{set=>node.Material=value;}
  public void Update(Func<Vector2,Vector2> pose){
   for(int i=0;i<rest.Length;i++)vertices[i]=pose(rest[i]);
   node.Polygon=vertices;
  }
 }
}











