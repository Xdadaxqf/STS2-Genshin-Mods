using Godot;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
namespace HutaoMod;
public sealed partial class Walnut{
 protected override ModAnimStateMachine? SetupCustomCombatAnimationStateMachine(Node root,CharacterModel character){
  if(root.GetNodeOrNull<Node2D>("Visuals") is not {} body)return null;
  var builder=ModAnimStateMachineBuilder.Create();
  builder.AddState("Idle",true).AsInitial();
  foreach(var id in PlumMotion.Times.Keys){
   if(id!="Idle"){
    var state=builder.AddState(id,false);
    if(id!="Dead")state.WithNext("Idle");
   }
   builder.AddAnyState(id,id);
  }
  foreach(var (a,b) in new[]{("Skill","Cast"),("Power","PowerUp"),("Hit","Hurt"),("Die","Dead"),("Death","Dead"),("Win","Victory")})builder.AddAnyState(a,b);
  return builder.Build(new PlumMotion(body));
 }
}
internal sealed class PlumMotion(Node2D body):IAnimationBackend{
 public static readonly Dictionary<string,float> Times=new(){["Idle"]=3,["Attack"]=.42f,["Heavy"]=.65f,["Cast"]=.64f,["Hurt"]=.41f,["Dead"]=.8f,["Revive"]=.48f,["Victory"]=1,["PowerUp"]=.65f};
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
  var offset=body.Position;var tint=body.Modulate;current=id;Started?.Invoke(id);
  if(body.GetNodeOrNull<Node2D>("HuTao") is {} model && model.HasMeta("wind"))model.GetMeta("wind").AsCallable().Call(id);
  tween=body.CreateTween();
  if(repeat)tween.SetLoops();
  tween.TweenMethod(Callable.From<float>(f=>{
   Pose(body,id,f);float blend=Mathf.SmoothStep(0,1,Math.Min(1,f*Times[id]/.09f));body.Position=offset.Lerp(body.Position,blend);body.Modulate=tint.Lerp(body.Modulate,blend);  }),0f,1f,Times[id]);
  if(!repeat)tween.TweenCallback(Callable.From(()=>{
   var queued=next;next=null;current="";Completed?.Invoke(id);
   if(current==""&&queued is {} q)Play(q.id,q.repeat);
  }));
 }
 internal static void Pose(Node2D body,string id,float f){
   float pulse=Mathf.Sin(Mathf.Pi*f);
   float Key(float u,float v)=>Mathf.SmoothStep(0,1,Math.Clamp((f-u)/(v-u),0,1));
   float thrust=Key(.2f,.42f)-Key(.48f,1),wind=Key(0,.2f)-Key(.2f,.42f);
   body.Position=id switch{
    "Attack"=>new(32*(Key(.06f,.3f)-Key(.32f,1)),-3*pulse),
    "Heavy"=>new(72*thrust-14*wind,6*wind-10*thrust),
    "Cast" or "PowerUp"=>new(-4*pulse,-8*pulse),
    "Hurt"=>new(-21*(Key(0,.18f)-Key(.18f,.78f))+3*(Key(.5f,.77f)-Key(.77f,1)),3*pulse),"Dead"=>new(0,f*26),"Revive"=>new(0,(1-f)*26),_=>Vector2.Zero};
   body.Modulate=id switch{
    "Dead"=>new Color(1,1,1,1-.85f*f),"Revive"=>new Color(1,1,1,.15f+.85f*f),
    "Hurt"=>new Color(1,1-.65f*pulse,1-.5f*pulse),
    "Cast" or "PowerUp" or "Victory"=>new Color(1+.42f*pulse,1+.14f*pulse,1),_=>Colors.White};
 }
}

