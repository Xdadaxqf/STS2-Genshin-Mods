#if GEO_TEST
using Godot;
namespace GeoMod;
internal sealed partial class GoldRig{
 internal static async Task Rehearsal(SubViewport vp,string folder){
  vp.Size=new(1280,720);
  var stage=new Node2D();vp.AddChild(stage);
  stage.AddChild(new Sprite2D{Texture=Art("hall"),Position=new(640,360),Scale=Vector2.One*(1280f/1672f),Modulate=new(.57f,.62f,.72f)});
  var hero=SovereignRig.Create();stage.AddChild(hero);hero.Position=new(224,563);
  var actors=new List<GoldRig>();
  for(int i=0;i<5;i++){
   var n=Create(i);stage.AddChild(n);n.Position=new(994,563);
   var rig=Find(n)!;rig.Manual=true;actors.Add(rig);n.Hide();
  }
  var label=new Label{Position=new(48,45),Modulate=new Color("ffe7b0")};label.AddThemeFontSizeOverride("font_size",29);label.AddThemeConstantOverride("outline_size",8);stage.AddChild(label);
  var footer=new Label{Position=new(49,634),Text="磐契     /     黄金屋                                   招式演示     ·     0.10.7",Modulate=new Color("efcf9c")};
  footer.AddThemeFontSizeOverride("font_size",20);stage.AddChild(footer);
  const int fps=30;
  using var ff=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{
    FileName=System.Environment.GetEnvironmentVariable("ENCODE_PATH")!,WorkingDirectory=folder,
    Arguments="-loglevel error -y -f rawvideo -pix_fmt rgba -s 1280x720 -r 30 -i - -c:v libx264 -preset veryfast -threads 5 -pix_fmt yuv420p -crf 16 -movflags +faststart Moves.mp4",
    UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true
  })!;
  using var pipe=ff.StandardInput.BaseStream;
  int index=0;
  async Task Frame(){
   await vp.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
   using var img=vp.GetTexture().GetImage();
   if(img.GetFormat()!=Image.Format.Rgba8)img.Convert(Image.Format.Rgba8);
   pipe.Write(img.GetData());index++;
  }
  foreach(var (actor,form,title,skills) in new (int,int,string,string)[]{
   (0,0,"火铳游击兵","LOAD AIM SHOT"),(1,0,"水铳重卫士","COVER HEAL WATER"),
   (2,0,"雷锤前锋军","SWEEP LIFT HAMMER"),(3,0,"火之债务处理人","IGNITE HIDE CLAIM SLASH"),
   (4,0,"达达利亚   ·   水形剑","TWIN VEIL"),(4,0,"达达利亚   ·   流水长枪","FLASH SURGE BURST"),
   (4,1,"邪眼解放","EDGE RUSH LOCK BOLT PIERCE"),(4,2,"魔王武装","LAND WEAVE CUT CHAIN NIGHT CALL WHALE")}){
   label.Text=title;
   foreach(var x in actors){x.root.Hide();x.blades=0;}
   var m=actors[actor];m.root.Show();m.SetFrame(form);m.root.Position=new(994,563);
   for(int j=0;j<11;j++){m.Seek(0,index/(float)fps);await Frame();}
   foreach(var skill in skills.Split(' ')){
    int hits=skill switch{"SURGE" or "RUSH" or "WEAVE" or "CLAIM"=>4,"CHAIN"=>3,"TWIN" or "EDGE"=>2,_=>1};
    var move=EnemyScore.Make(skill,hits);
    var target=hero.Position;
    if(skill is "HEAL" or "COVER"){var ally=actors[2];ally.root.Position=new(640,563);ally.root.Show();ally.Seek(0,index/(float)fps);target=ally.root.Position;}
    else if(actor==1)actors[2].root.Hide();
    WhaleStrikeFx? whale=null;
    if(skill=="WHALE"){whale=new WhaleStrikeFx(1280,720,new(224,422),.85f,false);stage.AddChild(whale.Root);}
    m.Begin(move,target-m.root.Position+new Vector2(0,-141),0);
    GD.Print("[Choreo] "+skill+" "+index);
    for(int j=0;j<Mathf.CeilToInt(move.Length*fps);j++){
     float sec=j/(float)fps;
     if(skill=="IGNITE"&&sec>=move.Strike)m.blades=3;
     if(skill=="CLAIM"&&sec>=move.Last)m.blades=0;
     whale?.SetTime(sec/move.Length);
     m.Seek(sec,index/(float)fps);
     if(j==Mathf.RoundToInt(move.Strike*fps)&&skill is not ("HEAL" or "COVER" or "VEIL" or "LIFT" or "HIDE" or "CALL" or "LOAD" or "AIM" or "LOCK"))SovereignRig.Signal(hero,"Hurt");
     await Frame();
    }
    whale?.Root.QueueFree();
    m.Advance(.14f);
    for(int j=0;j<5;j++){m.Advance(.0333f);await Frame();}
   }
  }
  pipe.Close();ff.WaitForExit();
  GD.Print("[Choreo] frames="+index+" exit="+ff.ExitCode);
 }
}
#endif

