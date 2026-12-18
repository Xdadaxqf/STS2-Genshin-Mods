using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
namespace GeoMod;

public abstract partial class HeartLogic {
 BadgeRow? meter;
 void Refresh(){
  if(NCombatRoom.Instance?.GetCreatureNode(Me) is not {} actor)return;
  SovereignRig.Crown(actor.Visuals,s.Crown);
  SovereignRig.Guard(actor.Visuals,opts.Effects?s.Jade:0);
  if(actor.GetNodeOrNull<Control>("%HealthBar") is not {} hp)return;
  var bar=hp.GetNodeOrNull<NPowerContainer>("%PowerContainer")??hp.FindChild("PowerContainer",true,false) as NPowerContainer;
  if(bar==null)return;
  if(meter==null||!meter.Attached(bar))meter=new BadgeRow(bar);
  meter.Update([
   ("Energy",s.Energy,$"当前岩能 {s.Energy}/20，满20点生成天星，消耗 {s.Cost} 点。"),
   ("Pillar",s.Pillars,$"当前 {s.Pillars}/{s.Cap} 根，每根基础伤害 {s.Base}。"),
   ("Jade",s.Jade,$"当前剩余 {s.Jade} 点，攻击增伤 {(Has<Throne>()?40:20)}%。"),
   ("Stance",s.Stance,s.Steady?"本场不会衰减。":$"每段额外造成 {s.Stance} 点伤害。"),
   ("Pact",s.Deals.Count,$"本回合已出 {s.Played} 张，目标为 {string.Join("、",s.Deals.Select(x=>x switch{"assault"=>$"攻击{s.Attacks}/2","balance"=>"攻击与技能各1","craft"=>$"技能{s.Skills}/2","commerce"=>"金币变化或另履一约",_=>"出4张牌"}))} 张。"),
   ("Done",s.Done,$"已完成 {s.Done} 份。"),
   ("Star",Ready?1:0,$"现在可消耗 {s.Cost} 点岩能。")
  ]);
 }
}

// Keep display-only counters out of the gameplay PowerModel list.
internal sealed class BadgeRow {
 readonly NPowerContainer bar;
 readonly Control root=new(){Name="GeoCounters",MouseFilter=Control.MouseFilterEnum.Ignore};
 readonly Dictionary<string,(TextureRect icon,Label number)> nodes=new();
 readonly Dictionary<string,string> notes=new();
 internal NHoverTipSet? ActiveTip {get;private set;}
 string? hovered;
 void Show(TextureRect icon,string key){
  hovered=key;
  ActiveTip=NHoverTipSet.CreateAndShow(icon,Terms.Tip(key,"\n"+notes[key]),HoverTip.GetHoverTipAlignment(icon));
 }
 void Hide(TextureRect icon,string key){
  NHoverTipSet.Remove(icon);
  if(hovered==key){hovered=null;ActiveTip=null;}
 }
 public bool Attached(NPowerContainer b)=>GodotObject.IsInstanceValid(root)&&root.GetParent()==b;
 public BadgeRow(NPowerContainer b){
  bar=b;
  bar.AddChild(root);
  bar.ChildOrderChanged+=Arrange;
  bar.Resized+=Arrange;
  root.VisibilityChanged+=()=>{if(!root.IsVisibleInTree()&&hovered is {} k)Hide(nodes[k].icon,k);};
  root.TreeExiting+=()=>{
   if(hovered is {} k)Hide(nodes[k].icon,k);
   if(!GodotObject.IsInstanceValid(bar))return;
   bar.ChildOrderChanged-=Arrange;
   bar.Resized-=Arrange;
  };
 }
 (TextureRect,Label) Make(string key){
  var icon=new TextureRect{Name=key,Texture=Terms.Icon(key),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=Control.MouseFilterEnum.Pass};
  var label=new Label{MouseFilter=Control.MouseFilterEnum.Ignore,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom};
  label.AddThemeColorOverride("font_outline_color",new Color("140e20"));
  label.AddThemeConstantOverride("outline_size",5);
  icon.AddChild(label);
  root.AddChild(icon);
  icon.MouseEntered+=()=>Show(icon,key);
  icon.MouseExited+=()=>Hide(icon,key);
  return(icon,label);
 }
 internal void Update((string key,decimal amount,string note)[] items){
  foreach(var (key,n,note) in items){
   if(!nodes.TryGetValue(key,out var pair))nodes[key]=pair=Make(key);
   bool show=n>0||key=="Energy";
   if(!show&&pair.icon.Visible)Hide(pair.icon,key);
   pair.icon.Visible=show;
   bool changed=notes.GetValueOrDefault(key)!=note;
   notes[key]=note;
   if(changed&&hovered==key)Show(pair.icon,key);
   pair.number.Text=key is "Star" or "Crown"?"":n.ToString("0");
  }
  Arrange();
 }
 internal void DisplayStates(params (string key,int? value,string note)[] items){
  foreach(var (key,pair) in nodes){
   if(!pair.icon.Visible||items.Any(item=>item.key==key))continue;
   if(hovered==key)Hide(pair.icon,key);
   pair.icon.Hide();
  }
  foreach(var (key,value,note) in items){
   if(!nodes.TryGetValue(key,out var pair))nodes[key]=pair=Make(key);
   pair.icon.Show();
   pair.number.Text=value?.ToString()??"";
   if(notes.GetValueOrDefault(key)==note)continue;
   notes[key]=note;
   if(hovered==key)Show(pair.icon,key);
  }
  Arrange();
 }
 void Arrange(){
  if(!GodotObject.IsInstanceValid(root)||!root.IsInsideTree())return;
  var powers=bar.GetChildren().OfType<NPower>().Where(p=>!p.IsQueuedForDeletion()).ToArray();
  float step=powers.FirstOrDefault()?.Size.X??36;
  if(step<10)step=36;
  int cols=Math.Max(1,Math.Max((powers.Length+1)/2,Mathf.CeilToInt(bar.Size.X/step)));
  int slot=powers.Length;
  foreach(var (icon,label) in nodes.Values){
   if(!icon.Visible)continue;
   icon.Size=Vector2.One*(step-2);
   icon.Position=new Vector2(slot%cols*step,slot/cols*step);
   label.AddThemeFontSizeOverride("font_size",Math.Max(12,(int)(step*(label.Text.Length>3?0.36:0.5))));
   label.Position=new Vector2(2,4);
   label.Size=icon.Size;
   slot++;
  }
 }
}






