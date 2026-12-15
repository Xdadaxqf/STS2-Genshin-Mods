using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Rooms;
namespace GeoMod;
public abstract partial class HeartLogic {
 Label? meter;
 void Refresh(){
  if(!LocalContext.IsMe(Owner)||NCombatRoom.Instance is not {} room)return;
  if(!GodotObject.IsInstanceValid(meter)){
   meter=new Label{Position=new Vector2(30,135),MouseFilter=Control.MouseFilterEnum.Ignore,ZIndex=45};
   meter.AddThemeFontSizeOverride("font_size",22);
   meter.AddThemeColorOverride("font_color",new Color("ffda86"));
   meter.AddThemeColorOverride("font_outline_color",new Color("21172b"));
   meter.AddThemeConstantOverride("outline_size",7);
   room.AddChild(meter);
  }
  string status=$"岩能 {s.Energy}/20  天星 {s.Cost}  "+(Ready?"◆":"◇")+"\n"+
   $"岩脊 {s.Pillars}/{s.Cap} × {s.Base}   玉璋 {s.Jade}\n枪势 {s.Stance}   履约 {s.Done}";
  if(s.Deals.Count>0)status+=$"   待履约 {s.Played}/{s.Deals.Max()}";
  if(s.Crown)status+="   ◆ 王座";
  if(meter!.Text!=status){
   meter.Text=status;
   meter.Modulate=new Color(1,0.78f,0.4f);
   meter.CreateTween().TweenProperty(meter,"modulate",Colors.White,0.28);
  }
 }
}
