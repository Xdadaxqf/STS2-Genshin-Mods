using Godot;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
namespace RaidenMod;
public sealed partial class Narukami{
 protected override ModAnimStateMachine? SetupCustomCombatAnimationStateMachine(Node root,CharacterModel character){
  if(root.GetNodeOrNull<Node2D>("Visuals") is not {} body)return null;
  var builder=ModAnimStateMachineBuilder.Create();
  builder.AddState("Idle",true).AsInitial();
  foreach(var id in EiMotion.Times.Keys){
   if(id!="Idle"){
    var state=builder.AddState(id,false);
    if(id!="Dead")state.WithNext("Idle");
   }
   builder.AddAnyState(id,id);
  }
  foreach(var (a,b) in new[]{("Skill","Cast"),("Power","PowerUp"),("Hit","Hurt"),("Die","Dead"),("Death","Dead"),("Win","Victory")})builder.AddAnyState(a,b);
  return builder.Build(new EiMotion(body));
 }
}
internal sealed class EiMotion(Node2D body):IAnimationBackend{
 public static readonly Dictionary<string,float> Times=new(){["Idle"]=3,["Attack"]=.42f,["Cast"]=.55f,["Hurt"]=.34f,["Dead"]=.8f,["Revive"]=.48f,["Victory"]=1,["PowerUp"]=.65f};
 public Node OwnerNode=>body.GetParent();
 public event Action<string>? Started,Completed,Interrupted;
 string current="";Tween? tween;
 (string id,bool repeat)? next;
 public bool HasAnimation(string id)=>Times.ContainsKey(id);
 public void Queue(string id,bool repeat)=>next=(id,repeat);
 public void Stop(){tween?.Kill();next=null;current="";}
 public void Play(string id,bool repeat){
  if(!HasAnimation(id)||!body.IsInsideTree())return;
  var old=current;Stop();
  if(old!="")Interrupted?.Invoke(old);
  current=id;Started?.Invoke(id);
  if(body.GetNodeOrNull<Node2D>("Magatsu") is {Visible:true} form)form.GetMeta("wind").AsCallable().Call(id);else if(body.GetNodeOrNull<Node2D>("Raiden") is {} model && model.HasMeta("wind"))model.GetMeta("wind").AsCallable().Call(id);
  tween=body.CreateTween();
  if(repeat)tween.SetLoops();
  tween.TweenMethod(Callable.From<float>(f=>{
   float pulse=Mathf.Sin(Mathf.Pi*f);
   body.Position=id switch{
    "Attack"=>new(55*Mathf.Sin(Mathf.Pi*Mathf.Pow(f,.65f)),0),
    "Hurt"=>new(-18*pulse,0),"Dead"=>new(0,f*26),"Revive"=>new(0,(1-f)*26),_=>Vector2.Zero};
   body.Modulate=id switch{
    "Dead"=>new Color(1,1,1,1-.85f*f),"Revive"=>new Color(1,1,1,.15f+.85f*f),
    "Hurt"=>new Color(1,1-.65f*pulse,1-.5f*pulse),
    "Cast" or "PowerUp" or "Victory"=>new Color(1+.32f*pulse,1,1+.8f*pulse),_=>Colors.White};
  }),0f,1f,Times[id]);
  if(!repeat)tween.TweenCallback(Callable.From(()=>{
   var queued=next;next=null;current="";Completed?.Invoke(id);
   if(current==""&&queued is {} q)Play(q.id,q.repeat);
  }));
 }
 internal static void Strike(Creature foe,bool full,bool eye=false){
  var node=MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(foe);
  if(node==null||!node.IsInsideTree())return;
  var fx=new Node2D{Position=new(0,-125),ZIndex=12};
  node.AddChild(fx);
  float t=0;
  fx.Draw+=()=>{
   float reach=(full?280:eye?88:160)*Mathf.Min(1,t*5);
   var axis=new Vector2(1,eye?0:-.28f);
   if(eye){
    for(int j=-1;j<=1;j+=2)
     for(int i=0;i<24;i++){
      Vector2 Pt(int k)=>new((k-12)*6,j*27*Mathf.Sin(k*Mathf.Pi/24));
      fx.DrawLine(Pt(i),Pt(i+1),new Color("cd89ff"),3,true);
     }
    fx.DrawCircle(Vector2.Zero,13,new Color("f7e6ff"));
   }
   for(int i=0;i<3;i++)fx.DrawLine(-axis*reach,axis*reach,new Color(i==0?"8b33ec66":i==1?"d08cff":"ffffff"),(i==0?25:i==1?8:3)*(1-t),true);
   if(!eye)for(int i=0;i<16;i++){
    Vector2 Bolt(int k)=>axis*reach*(k/8f-1)+Vector2.Up*Mathf.Sin(k*17+t*18)*(k%3==0?6:22);
    fx.DrawLine(Bolt(i),Bolt(i+1),new Color("d8a4ff"),2,true);
   }
  };
  var tw=fx.CreateTween();
  tw.TweenMethod(Callable.From<float>(v=>{t=v;fx.Modulate=new Color(1,1,1,1-v*v);fx.QueueRedraw();}),0f,1f,full?.63f:.34f);
  tw.TweenCallback(Callable.From(fx.QueueFree));
 }
}


