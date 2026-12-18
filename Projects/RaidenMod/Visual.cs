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
  var ring=new Node2D{Name="Ring",Position=new(-20,-242)};
  body.AddChild(ring);
  ring.Draw+=()=>{
   var lit=ring.GetMeta("count",0).AsInt32();
   DrawHalo(ring,lit);
  };
  EiRig.Attach(body);
  return root;
 }
 static readonly Texture2D?[] halos=new Texture2D?[10];
 internal static void DrawHalo(Node2D ring,int lit){
  lit=Math.Clamp(lit,0,9);
  if(halos[lit]==null){
   var asm=typeof(Narukami).Assembly;
   using var input=asm.GetManifestResourceStream("RaidenMod.Halo.charge"+lit+".png")!;
   var bytes=new byte[input.Length];input.ReadExactly(bytes);
   using var img=new Image();
   if(img.LoadPngFromBuffer(bytes)!=Error.Ok)throw new InvalidDataException("Halo "+lit);
   img.GenerateMipmaps();
   halos[lit]=ImageTexture.CreateFromImage(img);
  }
  ring.DrawTextureRect(halos[lit]!,new Rect2(-144,-144,288,288),false);
 }
 internal static void ShowRing(Node root,int n){
  if(root.GetNodeOrNull<Node2D>("Visuals/Ring") is not {} r)return;
  r.SetMeta("count",n);r.QueueRedraw();

 }
}

