using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
namespace RaidenMod;
public sealed partial class Narukami{
 protected override NCreatureVisuals? TryCreateCreatureVisuals(){
  var root=new NCreatureVisuals{Name="Ei"};
  void Part(Node node){root.AddChild(node);node.Owner=root;node.UniqueNameInOwner=true;}
  var body=new Node2D{Name="Visuals"};
  Part(body);
  Part(new Control{Name="Bounds",Size=new(222,340),Position=new(-111,-340),MouseFilter=Control.MouseFilterEnum.Ignore});
  Part(new Marker2D{Name="IntentPos",Position=new(0,-370)});
  Part(new Marker2D{Name="CenterPos",Position=new(0,-173)});
  Part(new Marker2D{Name="TalkPos",Position=new(40,-302)});
  Part(new Marker2D{Name="OrbPos",Position=new(-100,-270)});
  Part(new Control{Name="FormVfx",MouseFilter=Control.MouseFilterEnum.Ignore});
  var ring=new Node2D{Name="Ring",Position=new(-30,-234)};
  body.AddChild(ring);
  ring.Draw+=()=>{
   var lit=ring.GetMeta("count",0).AsInt32();
   ring.DrawArc(Vector2.Zero,103,0,Mathf.Tau,90,new Color("965ce9"),2,true);
   for(int i=0;i<9;i++){
    var v=Vector2.Up.Rotated((i-2)*Mathf.Tau/9)*103;
    ring.DrawCircle(v,10,new Color("35165e"));
    ring.DrawCircle(v,7,new Color(i<lit?"efd4ff":"765698"));
   }
  };
  EiRig.Attach(body);
  var label=new Label{Name="Resources",Position=new(-167,-383),Size=new(334,34),HorizontalAlignment=HorizontalAlignment.Center,MouseFilter=Control.MouseFilterEnum.Ignore};
  label.AddThemeConstantOverride("outline_size",5);
  label.AddThemeFontSizeOverride("font_size",19);
  body.AddChild(label);
  return root;
 }
 internal static void ShowRing(Node root,int n,int eye,int counter,string stored){
  if(root.GetNodeOrNull<Node2D>("Visuals/Ring") is not {} r)return;
  r.SetMeta("count",n);r.QueueRedraw();
  root.GetNode<Label>("Visuals/Resources").Text=stored==""?"":"净土 · "+stored;
 }
}

