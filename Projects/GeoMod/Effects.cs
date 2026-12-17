using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Context;
namespace GeoMod;
public abstract partial class HeartLogic{
 sealed record Options(bool Effects=true,bool Performance=false,float Speed=1,float Brightness=.85f,float Volume=.15f,
  bool Voices=true,float VoiceVolume=.78f,float VoiceCooldown=1.8f,bool ImpactShake=true,bool RareCutins=true);
 static readonly Options opts=ReadOptions();
 static Options ReadOptions(){
  try{
   var path=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Heart).Assembly.Location)!,"effects.json");
   if(System.IO.File.Exists(path))return System.Text.Json.JsonSerializer.Deserialize<Options>(System.IO.File.ReadAllText(path))??new();
  }catch(Exception e){GD.Print("[GeoMod] settings: "+e.Message);}
  return new();
 }
 AudioStreamPlayer? speaker;
 ulong spoken;
 string last="";
 internal static AudioStreamMP3 Clip(string id)=>new(){Data=Godot.FileAccess.GetFileAsBytes("res://GeoMod/voice/"+id+".mp3")};
 internal static string? Cue(CardModel? card,bool spear,string script)=>card switch{
  Star11=>"meteor", Meteor=>"heaven",Star10=>"law",Link10=>"law",Jade01=>"jade",Jade08 or Jade16=>"fortress",
  Pillar06 or Pillar08 or Pillar15=>"quake",Pillar01 or Pillar05 or Pillar13 or Rise=>"pillar",
  Jade06 or Jade14=>"unyielding",Jade15 or Jade13 or Ward=>"absorb",
  Pact01 or Pact04 or Pact09 or Pact06=>"pact",Pact03 or Pact10=>"gold",
  Spear12 or Spear15 or Spear10=>"strength",Spear07 or Spear13=>"unyielding",
  _ when card?.Type==CardType.Power=>"strength",
  _ when script.Contains("pillar")=>"pillar",
  _ when script.Contains("jade")=>"jade",
  _ when script.Contains("pact")=>"pact",
  _ when script.Contains("pulse")=>"quake",
  _ when spear&&script.Contains("times")=>"unyielding",
  _=>null
 };
 void Say(string? id,bool priority=false){
  if(id==null||!opts.Voices||opts.VoiceVolume<=0||NCombatRoom.Instance is not {} room)return;
  try{
   if(!LocalContext.IsMe(Owner))return;
   ulong now=Time.GetTicksMsec();
   if(!GodotObject.IsInstanceValid(speaker)||speaker!.GetParent()!=room){
    speaker=new AudioStreamPlayer{Name="ZhongliVoice",VolumeDb=Mathf.LinearToDb(Math.Clamp(opts.VoiceVolume,.001f,1))};
    room.AddChild(speaker);last="";
   }
   if(speaker.Playing)return;
   if(last!=""&&now-spoken<1000*Math.Clamp(opts.VoiceCooldown,0,15)&&(!priority||last==id))return;
   speaker.Stream=Clip(id);speaker.Play();spoken=now;last=id;
  }catch(Exception ex){GD.Print("[GeoMod] voice skipped: "+ex.Message);}
 }
 internal static string ActionFor(string cue)=>cue switch{
  "meteor"=>"Turn","crown"=>"PowerUp","spear" or "strike"=>"Attack",_=>"Cast"
 };

 async Task Present(CardModel? card,Creature? target,bool spear,string script,int hits){
  if(card==null||NCombatRoom.Instance is not {} room)return;
  try{
   var actor=room.GetCreatureNode(Me);
   if(actor==null)return;
   Say(Cue(card,spear,script),card is Meteor or Star11 or Link10);
   string id=card.GetType().Name;
   var trigger=card is Meteor or Star11?"Turn":card is GeoGuard or Jade01 or Ward?"Guard":card.Type==CardType.Power?"PowerUp":card.Type==CardType.Attack?"Attack":"Cast";
   SovereignRig.SetForm(actor.Visuals,card);
   SovereignRig.Signal(actor.Visuals,trigger);
   if(trigger=="Guard"&&opts.Effects)SovereignRig.Guard(actor.Visuals,s.Jade,true);
   if(!opts.Effects||opts.Brightness<=0)return;
   Vector2 feet=actor.GetBottomOfHitbox();
   IEnumerable<Creature> enemies=target?.IsEnemy==true?[target]:Battle.HittableEnemies;
   Vector2[] points=enemies.Select(e=>room.GetCreatureNode(e)).OfType<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>()
    .Select(n=>(card is Meteor or Star11?n.GetBottomOfHitbox()-new Vector2(0,91):n.GetBottomOfHitbox().Lerp(n.GetTopOfHitbox(),.38f))-feet).ToArray();
   if(card is not (Spear12 or Pact09)&&(card.Rarity is CardRarity.Rare or CardRarity.Ancient)&&opts.RareCutins&&!opts.Performance)
    Attach(room,new GeoStage("finisher",Vector2.Zero){Portrait=card.Portrait},feet,0);
   if(card is Spear12&&!opts.Performance)Attach(room,new GeoStage("dust",Vector2.Zero),feet,0);
   foreach(var (cue,point,wait) in CardScore.Sequence(id,points)){
    var stage=new GeoStage(cue,point,opts.Performance,hits,card.IsUpgraded);
    Attach(room,stage,feet,wait);
   }
   if(card is Meteor or Star11){
    var tree=room.GetTree();
    var delay=tree.CreateTimer(GeoStage.Impact/Math.Clamp(opts.Speed,.4f,3f),false);
    await tree.ToSignal(delay,SceneTreeTimer.SignalName.Timeout);
    if(GodotObject.IsInstanceValid(room)&&room.IsInsideTree()&&opts.Volume>0)ImpactSound(room);
    if(opts.ImpactShake&&GodotObject.IsInstanceValid(room)&&room.IsInsideTree())
     MegaCrit.Sts2.Core.Nodes.NGame.Instance?.ScreenShake(MegaCrit.Sts2.Core.Nodes.Vfx.Utilities.ShakeStrength.Strong,MegaCrit.Sts2.Core.Nodes.Vfx.Utilities.ShakeDuration.Short,84);
   }
  }catch(Exception ex){GD.Print("[GeoMod] presentation skipped: "+ex.Message);}
 }
 static void ImpactSound(Node room){
  byte[] pcm=new byte[44100];var rng=new Random(712);double low=0;
  for(int i=0;i<pcm.Length/2;i++){
   double t=i/22050.0,noise=2*rng.NextDouble()-1;
   low=.83*low+.17*noise;
   double hit=.62*Math.Sin(Math.Tau*(42*t+1.65*(1-Math.Exp(-36*t))))*Math.Exp(-5*t)
    +.58*noise*Math.Exp(-38*t)+low*1.36*Math.Exp(-4*t);
   short value=(short)(Math.Clamp(hit,-1,1)*31500*Math.Min(t*520,1));
   pcm[2*i]=(byte)value;pcm[2*i+1]=(byte)(value>>8);
  }
  var player=new AudioStreamPlayer{Stream=new AudioStreamWav{Data=pcm,MixRate=22050,Format=AudioStreamWav.FormatEnum.Format16Bits},VolumeDb=Mathf.LinearToDb(Math.Clamp(opts.Volume*3,0,1))};
  room.AddChild(player);player.Finished+=player.QueueFree;player.Play();
 }
 static void Attach(NCombatRoom room,GeoStage stage,Vector2 feet,float wait){
  room.AddChild(stage.Layer);
  stage.Layer.GlobalPosition=feet;
  stage.Layer.Modulate=new Color(1,1,1,Math.Clamp(opts.Brightness,0,1));
  stage.Start(Math.Clamp(opts.Speed,.4f,3f),wait);
 }
 void Fx(string kind){
  if(!opts.Effects||opts.Brightness<=0||NCombatRoom.Instance is not {} room)return;
  try{
   if(room.GetCreatureNode(Me) is {} actor)
    Attach(room,new GeoStage(kind,Vector2.Zero,opts.Performance),actor.GetBottomOfHitbox(),0);
  }catch(Exception ex){GD.Print("[GeoMod] status cue skipped: "+ex.Message);}
 }
}





