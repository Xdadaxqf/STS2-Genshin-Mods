using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
namespace RaidenMod;
internal sealed partial class DreamRig : IAnimationBackend
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Node, DreamRig> rigs = new();
    static readonly Dictionary<string, Texture2D> textures = new();
    internal static Texture2D Art(string file)
    {
        if (textures.TryGetValue(file, out var cached)) return cached;
        var asm = typeof(DreamRig).Assembly;
        using var input = asm.GetManifestResourceStream(asm.GetManifestResourceNames().Single(x => x.EndsWith("." + file + ".png")))!;
        var bytes = new byte[input.Length]; input.ReadExactly(bytes);
        using var image = new Image(); if (image.LoadPngFromBuffer(bytes) != Error.Ok) throw new InvalidDataException(file);
        return textures[file] = ImageTexture.CreateFromImage(image);
    }
    readonly NCreatureVisuals root = new() { Name = "DreamFoe" };
    readonly Node2D body = new() { Name = "Visuals" };
    readonly Sprite2D sprite = new();


    Tween? motion;
    public Node OwnerNode => root;
    public event Action<string>? Started, Completed, Interrupted;
    public static DreamRig? Find(Node? node) => node != null && rigs.TryGetValue(node, out var rig) ? rig : null;
    public static NCreatureVisuals Create()
    {
        var rig = new DreamRig(); rigs.Add(rig.root, rig); return rig.root;
    }
    static readonly string[] states = ["Idle", "Attack", "Cast", "Hurt", "Dead", "Revive", "Stun", "PowerUp"];
    public static ModAnimStateMachine? Bind(Node node)
    {
        if (Find(node) is not { } rig) return null;
        var b = ModAnimStateMachineBuilder.Create(); b.AddState("Idle", true).AsInitial();
        foreach (var id in states) { if (id != "Idle") { var state = b.AddState(id, false); if (id != "Dead") state.WithNext("Idle"); } b.AddAnyState(id, id); }
        b.AddAnyState("Hit", "Hurt"); b.AddAnyState("Die", "Dead"); b.AddAnyState("Death", "Dead");
        return b.Build(rig);
    }
    DreamRig()
    {
        int h = 455, w = 330;
        void Part(Node n) { root.AddChild(n); n.Owner = root; n.UniqueNameInOwner = true; }
        Part(body); body.AddChild(group);group.AddChild(sprite); 
        Part(new Control { Name = "Bounds", Size = new(w, h), Position = new(-w / 2, -h), MouseFilter = Control.MouseFilterEnum.Ignore });
        Part(new Marker2D { Name = "IntentPos", Position = new(0, -h - 36) });
        Part(new Marker2D { Name = "CenterPos", Position = new(0, -h / 2) });
        Part(new Marker2D { Name = "TalkPos", Position = new(-w * .38f, -h * .73f) });
        Part(new Marker2D { Name = "OrbPos", Position = new(80, -h + 70) });
        Part(new Control { Name = "FormVfx", MouseFilter = Control.MouseFilterEnum.Ignore });
        SetPhase(0);
        root.Ready += () => {
            var clock=sprite.CreateTween().SetLoops();
            clock.TweenMethod(Callable.From<float>(v=>{
                breath=v;
                if(phase==2&&!directing)RestPose();
            }),0f,Mathf.Tau*20,Mathf.Tau*20);
            var floatTween = sprite.CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            floatTween.TweenProperty(sprite,"position:y",-9f,1.65);
            floatTween.TweenProperty(sprite,"position:y",0f,1.65);
        };
    }
    internal void SetPhase(int index)
    {

        phase=index;
        if(index!=2)ResetStorm();
        if(index==2)Equip();
        else sprite.Texture=Art("Phase"+(index+1));
        foreach(var hand in hands)if(hand!=null)hand.Visible=index==2;
        if(hands[0]!=null){
            socket.Visible=empress.Visible=palm.Visible=index==2;
            sprite.SelfModulate=index==2?Colors.Transparent:Colors.White;
            if(index==2)Conduct(-1,0,Rhythm(0,false,false),false,false);
        }
        burst.Visible=false;
        sprite.Offset=new(0,-sprite.Texture.GetHeight()/2f);
        sprite.Scale=Vector2.One*(new float[]{365,425,457}[index]/sprite.Texture.GetHeight());
        if (root.IsInsideTree()){
            sprite.Modulate=new Color(2.6f,1.9f,3f);
            sprite.CreateTween().TweenProperty(sprite,"modulate",Colors.White,.55);
        }
    }
    public bool HasAnimation(string id) => states.Contains(id);
    string active="Idle";
    public void Stop(){motion?.Kill();motion=null;body.Position=Vector2.Zero;}
    public void Queue(string id,bool loop){}
    public void Play(string id,bool loop){
        if(!root.IsInsideTree() || active=="Dead")return;
        if(motion?.IsRunning()==true)Interrupted?.Invoke(active);
        if(id=="Dead")ResetStorm();
        Stop();active=id;Started?.Invoke(id);
        if(id=="Idle")return;
        motion=body.CreateTween();
        if(id=="Dead")motion.TweenProperty(body,"modulate:a",0f,.4);
        else{
            motion.TweenProperty(body,"position",id=="Hurt"?new Vector2(14,0):new Vector2(-60,-10),.12);
            motion.TweenProperty(body,"position",Vector2.Zero,.24);
        }
        motion.TweenCallback(Callable.From(()=>Completed?.Invoke(id)));
    }
}




