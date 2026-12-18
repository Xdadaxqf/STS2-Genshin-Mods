using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
namespace GeoMod;
internal static class GoldChat
{
    // Same component as FlavorSynchronizer. Never replace a real multiplayer ping.
    internal static void Say(Creature? speaker, string text)
    {
        var room = NCombatRoom.Instance;
        if (speaker == null || room == null || !room.IsInsideTree() || room.GetCreatureNode(speaker) is not { } actor) return;
        var parent = room.CombatVfxContainer;
        var name = "MintSpeech" + actor.GetInstanceId();
        var bubble = NSpeechBubbleVfx.Create(text, speaker, 3.1, speaker.Player?.Character.SpeechBubbleColor ?? VfxColor.White);
        if (bubble == null) return;
        if (parent.GetNodeOrNull<NSpeechBubbleVfx>(name) is { } old) { old.Name = "Fading" + old.GetInstanceId(); old.QueueFreeSafely(); }
        bubble.Name = name;
        parent.AddChildSafely(bubble);
    }
}
internal sealed partial class GoldRig : IAnimationBackend
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Node, GoldRig> rigs = new();
    static readonly Dictionary<string, Texture2D> textures = new();
    internal static Texture2D Art(string file)
    {
        if (textures.TryGetValue(file, out var cached)) return cached;
        var asm = typeof(GoldRig).Assembly;
        using var input = asm.GetManifestResourceStream(asm.GetManifestResourceNames().Single(x => x.EndsWith("." + file + ".png")))!;
        var bytes = new byte[input.Length]; input.ReadExactly(bytes);
        using var image = new Image(); if (image.LoadPngFromBuffer(bytes) != Error.Ok) throw new InvalidDataException(file);
        return textures[file] = ImageTexture.CreateFromImage(image);
    }
    readonly NCreatureVisuals root = new() { Name = "MintFoe" };
    readonly Node2D body = new() { Name = "Visuals" };
    readonly Sprite2D sprite = new() { RegionEnabled = true, RegionFilterClipEnabled = true };
    readonly int role;
    int phase = -1;
    Tween? motion;
    public Node OwnerNode => root;
    public event Action<string>? Started, Completed, Interrupted;
    public static GoldRig? Find(Node? node) => node != null && rigs.TryGetValue(node, out var rig) ? rig : null;
    public static NCreatureVisuals Create(int role)
    {
        var rig = new GoldRig(role); rigs.Add(rig.root, rig); return rig.root;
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
    GoldRig(int r)
    {
        role = r; int h = r == 4 ? 410 : r == 3 ? 340 : r == 2 ? 302 : 277, w = r >= 3 ? 300 : 207;
        void Part(Node n) { root.AddChild(n); n.Owner = root; n.UniqueNameInOwner = true; }
        Part(body); body.AddChild(sprite); InitializeMotion();
        Part(new Control { Name = "Bounds", Size = new(w, h), Position = new(-w / 2, -h), MouseFilter = Control.MouseFilterEnum.Ignore });
        Part(new Marker2D { Name = "IntentPos", Position = new(0, -h - 36) });
        Part(new Marker2D { Name = "CenterPos", Position = new(0, -h / 2) });
        Part(new Marker2D { Name = "TalkPos", Position = new(-w * .38f, -h * .73f) });
        Part(new Marker2D { Name = "OrbPos", Position = new(80, -h + 70) });
        Part(new Control { Name = "FormVfx", MouseFilter = Control.MouseFilterEnum.Ignore });
        SetFrame(0);
        root.Ready += () => Callable.From(Backdrop).CallDeferred();
    }
    void Backdrop()
    {
        if (!GodotObject.IsInstanceValid(root) || !root.IsInsideTree() || NCombatRoom.Instance is not { } room || room.Background == null) return;
        var bg = room.GetNode<Control>("%BgContainer");
        if (bg.HasNode("GoldenHall")) return;
        var rect = new TextureRect { Name = "GoldenHall", Texture = Art("hall"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = Control.MouseFilterEnum.Ignore, Size = room.Size, Modulate = new Color(.77f, .77f, .81f) };
        bg.AddChild(rect); rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); if (bg.Size.X < 100 || bg.Size.Y < 100) { rect.Size = room.Size; rect.GlobalPosition = room.GlobalPosition; }
    }
    internal void SetFrame(int next)
    {
        phase = next; held = -1; score = default; frameId = -5; hidden = false; Pose(-1);
    }
    internal void Show(GoldFoe m)
    {
        if (phase != m.Phase) { SetFrame(m.Phase); Play("Revive", false); }
        blades = m.BladeCount; locked = m.Changing;
        if (m.Move is "DENT" or "MISS" or "EXPOSE" or "BREAK") { held = -1; hidden = false; }
        if (!dead) Sample();
    }
    public bool HasAnimation(string id) => states.Contains(id);
    string active = "Idle";
    public void Stop() { motion?.Kill(); motion = null; body.Position = Vector2.Zero; }
    public void Queue(string id, bool loop) { }
    public void Play(string id, bool loop)
    {
        if (!root.IsInsideTree() || dead && id != "Revive") return;
        if (motion?.IsRunning() == true) Interrupted?.Invoke(active);
        Stop(); active = id; Started?.Invoke(id);
        if (id == "Idle") return; if (id == "Hurt") hitTime = 0; if (id == "Revive") { dead = false; body.Modulate = Colors.White; suit.Modulate = Colors.White; sparks.Show(); echoes.Show(); }
        motion = body.CreateTween();
        if (id == "Dead") { dead = true; sparks.Hide(); echoes.Hide(); motion.TweenProperty(body, "modulate:a", 0f, .5); }
        else
        {
            body.Modulate = id == "Revive" ? new Color(2, 1.6f, 2) : Colors.White;
            motion.TweenInterval(.12);
            motion.TweenInterval(.22);
            motion.Parallel().TweenProperty(body, "modulate", Colors.White, .22);
        }
        motion.TweenCallback(Callable.From(() => Completed?.Invoke(id)));
    }
}






