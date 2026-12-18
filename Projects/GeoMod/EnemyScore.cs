using Godot;
using static System.MathF;
using MegaCrit.Sts2.Core.Nodes.Rooms;
namespace GeoMod;

// A cue uses seconds at normal speed. Frame -1 is the original standing art.
// Poses within a combination advance on the same clock as each damage packet.
internal readonly record struct EnemyScore(string Id, float Length, float Strike, float Beat, int Hits)
{
    internal static EnemyScore Make(string id, int hits = 1)
    {
        var (lead, gap, settle) = id switch
        {
            "TWIN" => (.33f, .20f, .36f),
            "SURGE" => (.39f, .21f, .45f),
            "FLASH" => (.51f, 0f, .46f),
            "BURST" => (.52f, 0f, .52f),
            "EDGE" => (.29f, .16f, .37f),
            "RUSH" => (.30f, .16f, .42f),
            "BOLT" => (.53f, 0f, .43f),
            "PIERCE" => (.43f, 0f, .47f),
            "LAND" => (.53f, 0f, .45f),
            "CHAIN" => (.4f, .18f, .39f),
            "WEAVE" => (.44f, .16f, .39f),
            "NIGHT" => (.65f, 0f, .58f),
            "CUT" => (.48f, 0f, .49f),
            "CALL" => (.54f, 0f, .4f),
            "WHALE" => (WhaleStrikeFx.TotalSeconds * WhaleStrikeFx.ImpactAt, 0f, WhaleStrikeFx.TotalSeconds * (1 - WhaleStrikeFx.ImpactAt)),
            "SHOT" => (.42f, 0f, .29f),
            "WATER" => (.48f, 0f, .35f),
            "COVER" or "HEAL" => (.57f, 0f, .31f),
            "LIFT" => (.36f, 0f, .24f),
            "HAMMER" => (.49f, 0f, .45f),
            "SWEEP" => (.32f, 0f, .36f),
            "CLAIM" => (.33f, .145f, .35f),
            "SLASH" => (.31f, 0f, .42f),
            "LOCK" or "VEIL" => (.41f, 0f, .36f),
            "MISS" or "EXPOSE" or "BREAK" or "DENT" => (.25f, 0f, .33f),
            "MASK" or "ARMOR" => (.54f, 0f, .78f),
            _ => (.33f, 0f, .33f)
        };
        return new(id, lead + gap * (hits - 1) + settle, lead, gap, hits);
    }
    internal float Last => Strike + Beat * (Hits - 1);
    internal int Index(float t) => Beat == 0 ? 0 : Math.Clamp((int)Floor((t - Strike + .035f) / Beat), 0, Hits - 1);
    internal bool Melee => Id is "TWIN" or "FLASH" or "SURGE" or "EDGE" or "RUSH" or "PIERCE" or "LAND" or "CUT" or "CHAIN" or "SWEEP" or "HAMMER" or "IGNITE" or "CLAIM" or "SLASH";
    internal bool Heavy => Id is "HAMMER" or "LAND" or "CUT" or "NIGHT" or "BOLT" or "BURST";
    internal int Frame(float t)
    {
        float f = t / Strike;
        bool before = t < Strike - .042f;
        int i = Index(t);
        if (t > Last + (Length - Last) * .80f) return Id switch { "HIDE" => 0, "AIM" => 1, "LIFT" => 0, "CALL" => 5, _ => -1 };
        return Id switch
        {
            "AIM" => f < .38f ? 0 : 1,
            "SHOT" => t < .18f ? 1 : t < .47f ? 2 : 0,
            "LOAD" => 0,
            "MISS" => 2,
            "COVER" => f < .4f ? 0 : 1,
            "HEAL" => f < .4f ? 0 : 2,
            "WATER" => f < .25f ? 0 : t < .57f ? 1 : 2,
            "LIFT" => f < .29f ? 2 : 0,
            "HAMMER" => before ? 0 : 1,
            "SWEEP" => before ? 0 : 2,
            "DENT" => 1,
            "IGNITE" => before ? 0 : 2,
            "HIDE" => 0,
            "CLAIM" => before ? 0 : i % 2 == 0 ? 1 : 2,
            "EXPOSE" => 0,
            "SLASH" => before ? 2 : 1,
            "TWIN" => before ? (f < .43f ? 0 : 1) : i == 0 ? 2 : 3,
            "SURGE" => before ? 1 : i switch { 0 => 4, 1 => 3, 2 => 2, _ => 4 },
            "FLASH" => before ? (f < .52f ? 0 : 1) : 2,
            "VEIL" => f < .72f ? 0 : 5,
            "BURST" => f < .4f ? 0 : f < .86f ? 1 : 5,
            "EDGE" => before ? 1 : i == 0 ? 3 : 2,
            "RUSH" => before ? 0 : i % 2 == 0 ? 2 : 3,
            "LOCK" => f < .5f ? 1 : 5,
            "BOLT" => before ? 5 : 4,
            "PIERCE" => before ? (f < .5f ? 0 : 1) : 2,
            "LAND" => before ? (f < .47f ? 1 : 2) : 4,
            "WEAVE" => before ? 0 : i % 2 == 0 ? 3 : 5,
            "CUT" => before ? 1 : 2,
            "CALL" => f < .51f ? 0 : 5,
            "WHALE" => f < .56f ? 5 : f < .94f ? 2 : 4,
            "CHAIN" => before ? 1 : i switch { 0 => 3, 1 => 2, _ => 4 },
            "NIGHT" => before ? (f < .42f ? 0 : 1) : 5,
            "BREAK" => 4,
            "MASK" or "ARMOR" => 0,
            _ => -1
        };
    }
}

internal sealed partial class GoldRig
{
    internal static float Ease(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    internal static float Smooth(float a, float b, float t) => Ease((t - a) / (b - a));
    readonly Node2D sparks = new() { Name = "Technique", ZIndex = 10 };
    readonly Node2D echoes = new() { Name = "Afterimages", ZIndex = -1 };
    EnemyScore score;
    float clock, elapsed, hitTime = 1;
    float holdUntil = float.PositiveInfinity;
    int held = -1, blades;
    bool hidden, locked, dead;
    Vector2 destination, impact;
    float floorY;
    internal bool Manual { get; set; }
    internal void InitializeMotion()
    {
        BindCloth(); root.AddChild(echoes); root.AddChild(sparks); sparks.Draw += Paint; echoes.Draw += PaintEcho;
        root.Ready += () =>
        {
            float last = 0; clock = role * .63f;
            var tw = root.CreateTween().SetLoops();
            tw.TweenMethod(Callable.From<float>(v =>
            {
                var dt = v >= last ? v - last : v; last = v;
                if (!Manual) Advance(Min(.09f, dt));
            }), 0f, 120f, 120);
        };
    }
    internal void Advance(float dt)
    {
        clock += dt;
        var speed = HeartLogic.MintEffects.speed;
        hitTime += dt * speed;
        elapsed = Min(holdUntil, elapsed + dt * speed);
        if (score.Length > 0 && elapsed >= score.Length)
        {
            held = score.Id switch { "AIM" => 1, "LIFT" or "HIDE" => 0, "CALL" => 5, _ => -1 };
            score = default;
        }
        Sample();
    }
    internal void Begin(EnemyScore move, Vector2 center, float ground)
    {
        holdUntil = float.PositiveInfinity; score = move; elapsed = 0; held = -1; hitTime = 1;
        floorY = ground; impact = center;
        float reach = role switch { 2 => 168, 3 => 193, _ => move.Id == "FLASH" ? 245 : phase == 2 ? 199 : 186 };
        destination = new(Min(-48, center.X + reach), ground);
        if (move.Id != "HIDE") hidden = false;
        Sample();
    }
    internal void Seek(float sec, float absolute)
    {
        clock = absolute; elapsed = sec; Sample();
    }
    internal void Act(EnemyScore move, Creature? target)
    {
        var room = NCombatRoom.Instance;
        if (room == null || !root.IsInsideTree() || dead) return;
        Vector2 goal = new(-630, -137); float floor = 0;
        if (target != null && room.GetCreatureNode(target) is { } n)
        {
            var feet = root.ToLocal(n.GetBottomOfHitbox()); var head = root.ToLocal(n.GetTopOfHitbox());
            goal = feet.Lerp(head, .44f); floor = feet.Y;
        }
        Begin(move, goal, floor); if (move.Hits > 1) holdUntil = move.Strike + move.Beat * .65f;
    }
    // Damage itself waits for hit reactions. Never add a second full delay.
    internal async Task Beat(EnemyScore move, int i)
    {
        if (score != move || dead) return;
        holdUntil = i == move.Hits - 1 ? float.PositiveInfinity : move.Strike + (i + .65f) * move.Beat;
        await Wait(Max(0, move.Strike + i * move.Beat - elapsed));
    }
    internal void Release(EnemyScore move) { if (score == move) holdUntil = float.PositiveInfinity; }
    internal async Task Wait(float seconds)
    {
        if (Manual || !GodotObject.IsInstanceValid(root) || !root.IsInsideTree() || seconds <= 0) return;
        var timer = root.GetTree().CreateTimer(seconds / HeartLogic.MintEffects.speed);
        await timer.ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
    }
    Vector2 Travel(float now)
    {
        if (score.Length == 0) return Vector2.Zero;
        var s = score; float wind = Smooth(0, s.Strike * .52f, now);
        float dive = Smooth(s.Strike * (s.Id == "LAND" ? .57f : .48f), s.Strike, now);
        float back = Smooth(s.Last + .055f, s.Length, now);
        float drive = dive * (1 - back);
        float leap = s.Id switch { "LAND" => 159, "CUT" => 114, "BOLT" => 93, "NIGHT" => 98, "CALL" => 68, "LOCK" => 56, "HAMMER" => 64, "SLASH" => 36, "FLASH" => 46, _ => 0 };
        var p = new Vector2((s.Melee ? 37 : 12) * wind * (1 - dive), -leap * wind * (1 - (s.Id is "NIGHT" or "CALL" or "LOCK" ? back : dive)));
        if (s.Melee)
        {
            p += destination * drive;
            if (s.Beat > 0)
            {
                float cycle = (now - s.Strike) / s.Beat;
                float w = Sin(Math.Clamp(cycle, 0, s.Hits - 1) * PI);
                p += new Vector2((s.Id == "RUSH" ? 163 : 57) * w * w, -Abs(w) * (s.Id == "CHAIN" ? 78 : 24));
            }
            p.Y -= Sin(PI * back) * (s.Id == "LAND" ? 80 : 33);
        }
        if (s.Id is "SHOT" or "WATER") p.X += 21 * Smooth(.16f, .23f, now) * (1 - Smooth(.23f, .54f, now));
        if (s.Id is "DENT" or "EXPOSE" or "MISS" or "BREAK") p.X += 32 * Sin(PI * now / s.Length);
        return p;
    }
    void Sample()
    {
        if (dead) return;
        var s = score;

        var pos = Travel(elapsed);
        float turn = 0, alpha = 1;
        if (s.Length > 0)
        {
            float wind = Smooth(0, s.Strike * .55f, elapsed);
            float contact = Smooth(.55f * s.Strike, s.Strike, elapsed);
            float release = 1 - Smooth(s.Last + .04f, s.Length, elapsed);
            turn = (wind * (1 - contact) * .07f - (s.Id is "FLASH" or "PIERCE" or "HAMMER" ? .018f : s.Melee ? .073f : .025f) * contact) * release;
            if (s.Id == "HIDE") hidden = true;
            if (s.Id is "CLAIM" or "RUSH") alpha = 1 - .69f * release * Pow(Sin(PI * (elapsed - s.Strike) / s.Beat), 2);
        }
        if (hidden) alpha = .38f;
        if (role == 4 && phase == 2) pos.Y += Sin(clock * 2.52f) * 9 - 10;
        if (hitTime < .32f)
        {
            float q = hitTime / .32f; float k = Sin(PI * Pow(q, .61f)) * (1 - q);
            pos.X += k * 27; turn += k * .095f;
        }
        body.Position = pos; body.Rotation = turn;
        body.Scale = Vector2.One;
        body.ZIndex = s.Melee ? 5 : 0;
        Pose(s.Length > 0 ? s.Frame(elapsed) : held);
        suit.Modulate = locked ? new Color(.45f, .35f, .9f, .42f) : new Color(1 + Max(0, 1 - hitTime * 8), 1, 1, alpha);
        sparks.QueueRedraw(); echoes.QueueRedraw();
    }
}







