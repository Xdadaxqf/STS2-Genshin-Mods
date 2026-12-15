using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;
namespace GeoMod;
public abstract partial class HeartLogic{
 sealed record Options(bool Effects=true,bool Performance=false,float Speed=1,float Brightness=1,float Volume=0.15f);
 static readonly Options opts=ReadOptions();
 static Options ReadOptions(){
  try{
   var path=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Heart).Assembly.Location)!,"effects.json");
   if(System.IO.File.Exists(path))return System.Text.Json.JsonSerializer.Deserialize<Options>(System.IO.File.ReadAllText(path))??new();
  }catch(Exception e){GD.Print("[GeoMod] settings: "+e.Message);}
  return new();
 }
 void Fx(string kind,Creature? target=null){
  if(!opts.Effects||NCombatRoom.Instance is not {} room)return;
  try{
   if(room.GetCreatureNode(target??Me) is not {} actor)return;
   var layer=new Node2D{ZIndex=12};
   actor.AddChild(layer);
   var center=actor.GetTopOfHitbox().Lerp(actor.GetBottomOfHitbox(),0.5f);
   layer.GlobalPosition=center;
   bool star=kind=="meteor",rock=kind=="pillar",smash=kind=="break",reign=kind=="crown";
   int count=opts.Performance?1:star||smash?7:reign?5:3;
   float duration=(star||reign?0.65f:0.35f)/Math.Clamp(opts.Speed,0.3f,4f);
   var tw=layer.CreateTween().SetParallel();
   for(int i=0;i<count;i++){
    float size=star&&i==0?90:rock?36:smash?14:66+i*10;
    var offset=Vector2.Right.Rotated(i*Mathf.Tau/count)*((star||smash)&&i>0?90:0);
    var edge=new Line2D{Width=star?5:3,Closed=true,DefaultColor=new Color(i%2==0?"ffcb62":"fff2be"),Position=offset};
    layer.AddChild(edge);
    int sides=star||smash?4:6;
    for(int j=0;j<sides;j++)edge.AddPoint(Vector2.Up.Rotated(j*Mathf.Tau/sides)*size);
    if(rock){edge.Position=new Vector2(-90+i*34,100);edge.Scale=new Vector2(.48f,1.8f);}
    if(star)edge.Position+=new Vector2(80,-340);
    if(smash)edge.Position=Vector2.Zero;
    var finish=rock?edge.Position-Vector2.Down*98:smash?Vector2.Right.Rotated(i*Mathf.Tau/count)*140:offset;
    tw.TweenProperty(edge,"position",finish,duration*.72).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
    tw.TweenProperty(edge,"rotation",star?1.57f:rock?0:0.48f,duration);
    if(!rock)tw.TweenProperty(edge,"scale",Vector2.One*(star?1.3f:1.6f),duration);
   }
   layer.Modulate=new Color(1,1,1,Math.Clamp(opts.Brightness,0,1));
   tw.TweenProperty(layer,"modulate:a",0f,duration*.45).SetDelay(duration*.55);
   tw.Chain().TweenCallback(Callable.From(layer.QueueFree));
   if((star||reign)&&!opts.Performance&&opts.Volume>0){
    byte[] data=new byte[22050];
    for(int j=0;j<data.Length/2;j++){
     double t=j/22050.0;
     short v=(short)(Math.Min(1,t*70)*Math.Exp(-8*t)*12000*(Math.Sin(2*Math.PI*196*t)+Math.Sin(2*Math.PI*294*t)));
     data[2*j]=(byte)v;data[2*j+1]=(byte)(v>>8);
    }
    var player=new AudioStreamPlayer{Stream=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=22050,Data=data},VolumeDb=Mathf.LinearToDb(Math.Clamp(opts.Volume,0,1))};
    layer.AddChild(player);player.Play();
   }
  }catch(Exception e){GD.Print("[GeoMod] presentation skipped: "+e.Message);}
 }
}
