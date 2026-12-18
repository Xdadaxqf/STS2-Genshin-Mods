using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using static System.MathF;
namespace GeoMod;

// The snout travels through the selected target at the damage frame.
// Water clips the articulated body progressively on exit and re-entry.

internal sealed class WhaleStrikeFx
{
    internal const float TotalSeconds = 1.78f;
    internal const float ImpactAt = .68f;
    internal readonly Node2D Root = new() { Name = "TuntianWhale", ZIndex = 16 };
    readonly Node2D trail = new() { ZIndex = 0 };
    readonly Node2D splash = new() { ZIndex = 2 };
    readonly TideBody body;

    readonly Vector2 target;
    readonly float w, h, length, startX, water, lift, brightness;
    readonly bool low;
    float time;
    static float Sat(float v) => Math.Clamp(v, 0, 1);
    internal WhaleStrikeFx(float width, float height, Vector2 targetCenter, float light, bool lowDetail)
    {
        w = width; h = height; target = targetCenter; low = lowDetail;
        brightness = Math.Clamp(light, 0, 1);
        length = Min(w * .494f, Min(h * .85f, target.Y * 1.36f));
        water = Min(h * .91f, target.Y + .188f * h);
        startX = w * .84f;
        lift = Min(h * .47f, (water + target.Y) * .5f - h * .25f);
        body = new TideBody(low, water, h);
        Root.Modulate = new Color(1, 1, 1, brightness);
        Root.AddChild(trail); Root.AddChild(body.Skin); Root.AddChild(splash);
        trail.Draw += PaintTrail;
        splash.Draw += () => PaintSplash(splash);
        SetTime(0);
    }
    Vector2 PositionAt(float t)
    {
        float p = t / ImpactAt;
        float y0 = water + .12f * h;
        float x = Mathf.Lerp(startX, target.X, p + .036f * Sin(Tau * p));
        float y = Mathf.Lerp(y0, target.Y, p) - 4 * lift * p * (1 - p);
        if (p > 1)
        {
            float q = p - 1;
            x = target.X - (startX - target.X) * 1.226f * q / (1 + 2.6f * q);
            y = target.Y + q * (4 * lift + target.Y - y0) + q * q * h * 3.8f;
        }
        return new(x, y);
    }
    internal void SetTime(float t)
    {
        time = Sat(t);
        body.Pose(PositionAt(time), length, time);
        trail.QueueRedraw(); splash.QueueRedraw();
    }
    void Ripples(Vector2 source, float q)
    {
        if (q <= 0 || q >= 1) return;
        for (int j = 0; j < 3; j++)
        {
            float k = Sat((q - j * .094f) * 1.28f);
            float rx = h * (.08f + .46f * (1 - Pow(1 - k, 2)));
            float a = (1 - k) * Sat(k * 14);
            var prev = source + new Vector2(rx, 0);
            for (int i = 1; i <= 60; i++)
            {
                float v = i * Tau / 60;
                var next = source + new Vector2(Cos(v) * rx, Sin(v) * rx * .132f + Sin(9 * v + q * 18) * h * .003f);
                if (i % 15 != 0) trail.DrawLine(prev, next, new Color(.44f, .93f, 1, a * (.56f + .32f * Cos(v * 5))), h * .0042f, true);
                prev = next;
            }
        }
    }
    void PaintTrail()
    {
        Ripples(new(startX - .05f * w, water), time * 1.81f);
        Ripples(new(target.X, water), (time - ImpactAt) / (1 - ImpactAt));
        for (int j = 0; j < 2; j++)
        {
            float k = j == 0 ? time * 2.8f : (time - ImpactAt) * 3.15f;
            if (k <= 0 || k >= 1) continue;
            int count = low ? 19 : 54;
            for (int i = 0; i < count; i++)
            {
                float seed = Sin(2.39996f * i + 11.31f) * Cos(5.139f * i);
                float u = Sat(1.55f * k - .55f * Abs(seed));
                float dx = (i % 2 == 0 ? 1 : -1) * (.025f + .46f * Abs(seed));
                float up = .08f + .25f * Abs(Sin(12.142f * i + seed * 2));
                Vector2 At(float f) => new((j == 0 ? startX - w * .05f : target.X) + dx * h * f, water - 4 * f * (1 - f) * up * h);
                var point = At(u);
                float a = Sat(u * 16) * (1 - u);
                trail.DrawLine(At(Max(0, u - .043f)), point, new Color(.09f, .69f, 1, a * .56f), h * .008f, true);
                trail.DrawCircle(point, h * (.002f + .003f * Abs(seed)), new Color(.76f, 1, 1, a));
            }
        }
        if (time > .06f && time < .96f && body.Tail.Y < water)
        {
            float a = Sat((.96f - time) * 8) * Sat((water - body.Tail.Y) / (.16f * h)) * Sat((time - .06f) * 10);
            float r = h * .13f;
            for (int i = 0; i < 4; i++) trail.DrawCircle(body.Tail, r * (1 + i * .4f), new Color(.12f, .68f, 1, .018f * a));
            for (int j = 0; j < (low ? 9 : 32); j++)
            {
                float age = (time * 2.3f + j * .618f) % 1;
                Vector2 p = body.Tail + new Vector2(.36f * age, Sin(j * 17.36f) * .11f * age + .16f * age * age) * h;
                if (p.Y < water) trail.DrawCircle(p, h * .005f * (1 - age), new Color(.58f, .95f, 1, (1 - age) * a * .82f));
            }
        }
    }
    void Foam(Node2D c, float x, float q)
    {
        if (q <= 0 || q >= 1) return;
        var origin = new Vector2(x, water);
        float fade = Sat(q * 12) * Sat((1 - q) * 3);
        float radius = h * (.09f + .28f * q);
        for (int j = 0; j < 2; j++)
        {
            int side = j * 2 - 1;
            for (int k = 0; k < 8; k++)
            {
                float u = Abs(Sin(72.19f * k + j * 31.4f));
                float height = .032f + .16f * u;
                var heel = origin + new Vector2(side * radius * (k / 8f) * (.75f + .35f * u), 0);
                Vector2 Top(float a) => heel + new Vector2(side * a * h * (.04f + .14f * q), -h * height * fade * (a + .18f * Sin(PI * a)));
                for (int l = 0; l < 7; l++)
                {
                    var tip = Top((l + 1) / 7f); var foot = Top(l / 7f);
                    float thickness = h * (.023f - .0034f * l) * fade;
                    c.DrawLine(foot, tip, new Color(.02f, .66f, .97f, .46f * fade), thickness * 1.7f, true);
                    c.DrawLine(foot, tip, new Color(.74f, .99f, 1, .65f * fade), thickness * .46f, true);
                }
            }
        }
        for (int i = 0; i < (low ? 21 : 66); i++)
        {
            float delta = Sin(i * 4.13f) * radius;
            float v = Abs(Sin(i * 17.321f));
            var p = origin + new Vector2(delta, -h * .018f * Sin(q * 21 + i * 5));
            c.DrawCircle(p, h * (.007f + .012f * v) * fade, new Color(.15f, .8f, 1, .42f * fade));
            c.DrawCircle(p, h * (.002f + .005f * v) * fade, new Color(.9f, 1, 1, .87f * fade));
        }
    }
    void PaintSplash(Node2D c)
    {
        float p = Sat(time / ImpactAt);
        Foam(c, startX - .045f * w, (time - .034f) / .34f); Foam(c, target.X, (time - .698f) / .302f);
        if (p > .24f && time <= ImpactAt)
        {
            float k = Sat((p - .24f) / .76f);
            float r = h * (.045f + .105f * k);
            c.DrawCircle(target + new Vector2(0, h * .07f), h * (.10f + .13f * k), new Color("26c6ff", .032f + .065f * k));
            for (int i = 0; i < 3; i++)
            {
                float a = time * 5.2f + i * 2.09f;
                c.DrawArc(target + new Vector2(0, h * .07f), r * (.68f + .17f * i), a, a + 2.05f - i * .16f, 30,
                    new Color(i == 1 ? "dffcff" : "5bddff", .15f + .38f * k), (2f + i) * Math.Min(1f, w / 1280f), true);
            }
        }
        if (time <= ImpactAt) return;
        float q = Sat((time - ImpactAt) / (1 - ImpactAt));
        float fade = Sat(1 - q * 1.06f);
        float flash = Sat(1 - q * 6f);
        float unit = Math.Min(1.15f, w / 1280f);
        var hit = target + new Vector2(0, h * .035f);
        float R = h * .22f;
        if (flash > 0)
        {
            c.DrawCircle(hit, R * (1.15f + .85f * q), new Color("72e5ff", .16f * flash));
            c.DrawCircle(hit, R * (.56f + .40f * q), new Color("e8ffff", .30f * flash));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tau / 12 + .13f + q * .55f;
                var dir = new Vector2(Cos(a), Sin(a));
                var p0 = hit + dir * R * (.30f + .35f * q);
                var p1 = hit + dir * R * (1.0f + 1.15f * flash + .5f * q);
                c.DrawLine(p0, p1, new Color("9beeff", .62f * flash), (2.5f + 4 * flash) * unit, true);
                c.DrawLine(p0, p1, new Color("ffffff", .48f * flash), 1.5f * unit, true);
            }
        }
        for (int i = 0; i < 3; i++)
        {
            float r = R * (.56f + 1.00f * q + .23f * i);
            float a = i * 1.71f + q * 1.1f;
            c.DrawArc(hit, r, a, a + 2.05f, 48, new Color("45d8ff", .56f * fade * (1 - .16f * i)), (4.5f + 4f * fade) * unit, true);
            c.DrawArc(hit, r * 1.012f, a + .08f, a + 1.72f, 44, new Color("e5ffff", .58f * fade), (1.4f + 1.4f * fade) * unit, true);
        }
        int drops = low ? 14 : 46;
        for (int i = 0; i < drops; i++)
        {
            float rnd = Abs(Sin(i * 37.19f + 1.73f));
            float spread = (i / (float)(drops - 1) - .5f) * 2.72f + Sin(i * 9.17f) * .19f;
            float vx = Sin(spread) * w * (.15f + .20f * rnd);
            float vy = -Cos(spread) * h * (.53f + .28f * rnd);
            Vector2 At(float u) => hit + new Vector2(vx * u, vy * u + h * .94f * u * u);
            var pos = At(q); var prev = At(Math.Max(0, q - .035f));
            float a = fade * Sat(q * 12) * (.62f + .32f * rnd);
            float stroke = (2.6f + rnd * 4.8f) * unit * (.55f + .45f * fade);
            c.DrawLine(prev, pos, new Color("4bd7ff", .52f * a), stroke * 1.9f, true);
            c.DrawLine(prev, pos, new Color("ddffff", .76f * a), stroke * .78f, true);
            if (!low) c.DrawCircle(pos, (1.4f + rnd * 2.2f) * unit, new Color("eeffff", .82f * a));
        }
    }

    internal static async Task Play(NCombatRoom room, NCreature target, float speed, float light, bool low)
    {
        if (!GodotObject.IsInstanceValid(room) || !GodotObject.IsInstanceValid(target) || !target.IsInsideTree()) return;
        var size = room.Size;
        if (size.X < 100 || size.Y < 100) size = room.GetViewportRect().Size;
        var feet = target.GetBottomOfHitbox();
        var head = target.GetTopOfHitbox();
        var center = feet.Lerp(head, .52f);
        center.X = Math.Clamp(center.X, size.X * .08f, size.X * .44f);
        center.Y = Math.Clamp(center.Y, size.Y * .36f, size.Y * .82f);
        var fx = new WhaleStrikeFx(size.X, size.Y, center, light, low);
        room.AddChild(fx.Root);
        fx.Root.GlobalPosition = Vector2.Zero;
        float duration = TotalSeconds / Math.Clamp(speed, .5f, 3f);
        var tween = fx.Root.CreateTween();
        tween.TweenMethod(Callable.From<float>(fx.SetTime), 0f, 1f, duration);
        tween.TweenCallback(Callable.From(fx.Root.QueueFree));
        var timer = fx.Root.GetTree().CreateTimer(ImpactAt * duration);
        await timer.ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
        if (GodotObject.IsInstanceValid(room) && room.IsInsideTree()) HeartLogic.MintImpact(room);
    }

#if GEO_TEST
    internal static void CheckMotion()
    {
        foreach (bool lite in new[]{false,true})
        foreach (int width in new[]{960,1280,1680})
        foreach (float height in new[]{.42f,.60f,.78f})
        {
            var target=new Vector2(.22f*width,720*height);
            var fx=new WhaleStrikeFx(width,720,target,.85f,lite);
            try{
                for(int i=0;i<=50;i++){
                    fx.SetTime(i/50f);
                    if(!fx.body.Tail.IsFinite())throw new Exception("whale pose");
                }
                fx.SetTime(ImpactAt);
                if(fx.PositionAt(ImpactAt).DistanceTo(target)>.01f||fx.body.Tail.Y>=fx.water)
                    throw new Exception("whale impact");
                fx.SetTime(1);
                if(fx.body.Tail.Y<=fx.water)throw new Exception("whale exit");
            }finally{fx.Root.Free();}
        }
        GD.Print("[Whale] 18 motion checks passed");
    }
    internal static async Task Preview(SubViewport vp, string folder)
    {
        vp.Size = new Vector2I(1280, 720);
        var stage = new Node2D(); vp.AddChild(stage);
        var hall = new Sprite2D { Texture = GoldRig.Art("hall"), Position = new(640, 360), Scale = Vector2.One * (1280f / 1672f) };
        stage.AddChild(hall);hall.Modulate=new(.52f,.58f,.71f);
        var stand = SovereignRig.Create(); stage.AddChild(stand); stand.Position = new(220, 590);
        var boss=GoldRig.Create(4); stage.AddChild(boss);GoldRig.Find(boss)!.SetFrame(2);boss.Position=new(1060,590);var target = new Vector2(220, 435);
        var label = new Label { Position = new(72, 54), Modulate = new("c9f5ff") };
        label.AddThemeFontSizeOverride("font_size", 34); label.AddThemeConstantOverride("outline_size", 8);
        label.Text = "吞天之鲸"; stage.AddChild(label);
        var fx = new WhaleStrikeFx(1280, 720, target, 1f, false); stage.AddChild(fx.Root); fx.Root.GlobalPosition = Vector2.Zero;
        const int frames = 108;
        for (int i = 0; i < frames; i++)
        {
            fx.SetTime(i / (float)(frames - 1));
            await vp.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var frame = vp.GetTexture().GetImage();
            if (frame.SavePng(System.IO.Path.Combine(folder, $"whale{i:D3}.png")) != Error.Ok) throw new Exception("whale frame");
        }
        fx.Root.QueueFree();
        GD.Print("[Whale] rendered " + frames + " preview frames");
    }
#endif
}





