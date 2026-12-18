using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
namespace HutaoMod;
public sealed partial class Walnut{
 protected override NCreatureVisuals? TryCreateCreatureVisuals(){
  var root=new NCreatureVisuals{Name="Walnut"};
  void Part(Node node){root.AddChild(node);node.Owner=root;node.UniqueNameInOwner=true;}
  var body=new Node2D{Name="Visuals"};
  Part(body);
  Part(new Control{Name="Bounds",Size=new(222,340),Position=new(-111,-340),MouseFilter=Control.MouseFilterEnum.Ignore});
  Part(new Marker2D{Name="IntentPos",Position=new(0,-370)});
  Part(new Marker2D{Name="CenterPos",Position=new(0,-173)});
  Part(new Marker2D{Name="TalkPos",Position=new(40,-302)});
  Part(new Marker2D{Name="OrbPos",Position=new(-100,-270)});
  Part(new Control{Name="FormVfx",MouseFilter=Control.MouseFilterEnum.Ignore});


  PlumRig.Attach(body);

  return root;
 }
}



