#if HU_TEST
using Godot;
using static System.MathF;
namespace HutaoMod;
static class Frames {
 public static async Task Run(){
  var tree=(SceneTree)Godot.Engine.GetMainLoop();
  var vp=new SubViewport{Size=new(1152,648),RenderTargetUpdateMode=SubViewport.UpdateMode.Always,Msaa2D=Viewport.Msaa.Msaa2X};
  tree.Root.AddChild(vp);
  var scene=new Node2D();vp.AddChild(scene);
  var font=new SystemFont{FontNames=["Microsoft YaHei UI","Microsoft YaHei"]};
  var basePoint=new Vector2(309,562);var center=basePoint-new Vector2(0,223);var goal=new Vector2(861,323);
  var scale=Vector2.One*1.4f;
  string title="";
  scene.Draw+=()=>{
   scene.DrawRect(new Rect2(0,0,1152,648),new Color("201827"));
   for(int j=36;j>0;j--)scene.DrawCircle(new Vector2(550,471),j*22,new Color(.48f,.15f,.13f,.018f));
   scene.DrawLine(new(0,564),new(1152,564),new Color("734445"),2);
   scene.DrawLine(new(48,83),new(1104,83),new Color("62414b"),1);
   scene.DrawString(font,new(50,58),"往生堂    /    胡桃",HorizontalAlignment.Left,-1,26,new Color("f7ddbd"));
   scene.DrawString(font,new(770,58),title,HorizontalAlignment.Right,328,25,new Color("ffba7b"));
   scene.DrawString(font,new(51,613),"HUTAO    /    0.6.0                                      COMBAT MOTION STUDY",HorizontalAlignment.Left,-1,16,new Color("bb9294"));
   scene.DrawString(font,new(719,613),"隔离场景演示",HorizontalAlignment.Right,380,18,new Color("bb9294"));
   for(int i=0;i<3;i++)scene.DrawArc(goal,36+i*23,0,Tau,100,new Color("875455"),1.4f,true);
   for(int i=0;i<4;i++){var v=Vector2.Right.Rotated(i*PI/2);scene.DrawLine(goal+v*72,goal+v*95,new Color("c07c64"),3);}
   scene.DrawCircle(goal,6,new Color("af6854"));
  };
  var stage=new Node2D{Position=basePoint,Scale=scale};vp.AddChild(stage);
  var body=new Node2D();stage.AddChild(body);PlumRig.Attach(body);
  var model=body.GetNode<Node2D>("HuTao");
  var tick=model.GetMeta("tick").AsCallable();var cue=model.GetMeta("wind").AsCallable();
  var vfx=new Node2D{Position=center,Scale=scale};vp.AddChild(vfx);
  var effects=new List<(PlumFx fx,int start)>();
  (int frame,string id,string label)[] timeline=[
   (0,"Idle","待机   ·   呼吸与衣摆"),(93,"Attack","普通攻击"),(126,"Heavy","重击   ·   穿蝶"),(164,"Hurt","受击"),
   (195,"Cast","蝶引来生   ·   火蝶环绕"),(254,"Attack","血梅香   ·   附着"),(290,"Idle","血梅香   ·   燃烧与凋谢"),
   (345,"Cast","安神秘法   ·   幽灵出击"),(361,"Idle","安神秘法   ·   回复生命"),(405,"Idle","待机   ·   回位")];
  Directory.CreateDirectory("frames");
  for(int i=0;i<435;i++){
   var (start,id,label)=timeline.Last(e=>e.frame<=i);
   if(i==start){title=label;scene.QueueRedraw();if(id!="Idle")cue.Call(id);}
   var act=timeline.Last(e=>e.frame<=i&&(e.id!="Idle"||e.frame==0));
   tick.Call(1f/30);PlumMotion.Pose(body,act.id,Math.Min(1,(i-act.frame)/(30*PlumMotion.Times[act.id])));
   void Add(string name,bool onFoe=false){
    var d=(goal-center)/scale;var fx=new PlumFx(name,onFoe?Vector2.Zero:d);
    fx.Mount(vfx,onFoe?d:Vector2.Zero);effects.Add((fx,i));
   }
   switch(i){
    case 97:case 258:Add("cut");break;
    case 134:Add("cleave");break;
    case 201:Add("dance");break;
    case 260:Add("mark",true);break;
    case 290:Add("burn",true);break;
    case 303:Add("fall",true);break;
    case 345:Add("spirit");break;
    case 358:Add("heal");break;
   }
   foreach(var (fx,begin) in effects)fx.Seek((i-begin)/30f);
   await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
   using var img=vp.GetTexture().GetImage();
   if(img.SavePng($"frames/f{i:D3}.png")!=Error.Ok)throw new Exception("frame");
  }
  vp.QueueFree();GD.Print("[HT] RENDER PASS");
 }
}
#endif
