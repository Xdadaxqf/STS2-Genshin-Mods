using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using static System.MathF;
namespace GeoMod;
public abstract partial class HeartLogic
{
    internal static (bool enabled, bool low, float speed, float brightness) MintEffects => (opts.Effects, opts.Performance, Math.Clamp(opts.Speed, .5f, 3), Math.Clamp(opts.Brightness, 0, 1.5f));
    internal static void MintImpact(NCombatRoom room)
    {
        if (opts.Volume > 0) ImpactSound(room);
        if (opts.ImpactShake) MegaCrit.Sts2.Core.Nodes.NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short, 72);
    }
}
internal sealed class GoldFx(string id, int phase, Vector2 hero, bool lite)
{
    readonly Node2D canvas = new() { ZIndex = 12 };
    float t;
    static float Sat(float v) => Math.Clamp(v, 0, 1);
    static Vector2 Ray(float a) => new(Cos(a), Sin(a));
    readonly Color glow = new(id == "WHALE" || phase == 0 && id != "MASK" ? "20c8ff" : id == "ARMOR" || phase == 2 ? "ae4cff" : "9654ff");
    readonly Color core = new(id == "WHALE" || phase == 0 && id != "MASK" ? "c9ffff" : "ffdeff");
    void Beam(Vector2 a, Vector2 b, float w, float f)
    {
        if (f <= 0) return;
        if (!lite) canvas.DrawLine(a, b, new Color(glow, .14f * f), w * 6, true);
        canvas.DrawLine(a, b, new Color(glow, .8f * f), w * 2.3f, true);
        canvas.DrawLine(a, b, new Color(core, f), w, true);
    }
    void Bolt(Vector2 a, Vector2 b, int seed, float alpha)
    {
        var p = a; var dir = (b - a).Normalized().Orthogonal();
        for (int i = 1; i <= 14; i++)
        {
            float x = i / 14f; var q = a.Lerp(b, x) + dir * (Sin(x * PI) * Sin(73 * i + seed * 15 + Floor(16 * t)) * 41);
            Beam(p, q, 3, alpha);
            if (i % 4 == 1 && !lite) Beam(p, p + (q - p) * 1.8f + dir * 39, 1, alpha * .64f);
            p = q;
        }
    }
    void Burst(Vector2 origin, float q, float radius)
    {
        if (q <= 0 || q >= 1) return;
        float f = 1 - q;
        for (int i = 0; i < (lite ? 12 : 41); i++)
        {
            var n = Ray(i * 2.4f); var p = origin + n * (radius * (1 - f * f) * (.8f + .34f * Sin(i * 3)));
            p.Y += q * q * 110;
            Beam(p, p + n * (5 + f * 38), 1 + i % 3, f);
        }
        for (int i = 0; i < 3; i++) canvas.DrawArc(origin, radius * (1 - f * f) * (.7f + .11f * i), i * 2 + q, i * 2 + q + 1.85f, 42, new Color(core, f), 2 + 3 * f, true);
    }
    void Draw()
    {
        float a = Sat(t * 6) * Sat((1 - t) * 4);
        if (id is "MASK" or "ARMOR")
        {
            bool armor = id == "ARMOR"; float r = (armor ? 206 : 164) * (1 - .32f * Cos(t * PI));
            canvas.DrawCircle(Vector2.Zero, r, new Color(new Color("120c36"), a * .61f));
            for (int j = 0; j < 3; j++) for (int i = 0; i < 6; i++)
                {
                    float k = i * Tau / 6 + t * (j % 2 == 0 ? 1 : -1) * 2;
                    float d = r * (.85f + .13f * j);
                    canvas.DrawArc(Vector2.Zero, d, k, k + .94f, 22, new Color(j == 1 ? core : glow, a), j == 1 ? 2 : 5, true);
                    var n = Ray(k); var w = n.Orthogonal() * 7; var p = n * d;
                    canvas.DrawColoredPolygon([p - w, p + n * 28, p + w, p - n * 12], new Color(core, a));
                }
            for (int i = -1; i <= 1; i++) Bolt(new Vector2(i * r, -540), new Vector2(i * 37, 141), i, Sat(1 - Abs(t - .42f) * 4));
            if (armor) for (int side = -1; side <= 1; side += 2) for (int j = 0; j < 7; j++)
                    {
                        var tip = new Vector2(side * (198 + 32 * j), 58 - 48 * j) * Sat(t * 2);
                        var start = new Vector2(side * 48, 22 + j * 11);
                        canvas.DrawColoredPolygon([start, tip, start + new Vector2(0, 48)], new Color(glow, .52f * a));
                        Beam(start, tip, 2, a);
                    }
            float open = Sat((t - .26f) * 5) * a;
            if (open > 0)
            {
                canvas.DrawColoredPolygon([new(-114, 0), new(0, -43 * open), new(114, 0), new(0, 43 * open)], new Color(core, open));
                canvas.DrawCircle(Vector2.Zero, 32 * open, new Color("391369")); Beam(new(0, -28 * open), new(0, 28 * open), 6, open);
                Beam(new(-285, 0), new(285, 0), 2, open);
            }
            Burst(Vector2.Zero, (t - .33f) * 1.55f, 332); return;
        }
        if (id == "WHALE")
        {
            for (int i = 0; i < 3; i++)
            {
                float q = Sat((t - .26f - i * .06f) * 2.1f);
                if (q <= 0 || q >= 1) continue;
                Vector2 last = default;
                for (int j = 0; j <= 48; j++)
                {
                    float k = j * Tau / 48;
                    var p = hero + new Vector2(Cos(k) * 460 * q, 117 + Sin(k) * 79 * q - 64 * q * i);
                    if (j > 0) Beam(last, p, 5 - i, 1 - q); last = p;
                }
            }
            Burst(hero, (t - .29f) * 1.45f, 394); return;
        }
        if (id is "BOLT" or "PIERCE" or "NIGHT") for (int i = -1; i <= 1; i++) Bolt(hero + new Vector2(155 * i, -620), hero + new Vector2(30 * i, 92), i, a);
        else
        {
            for (int i = 0; i < (phase == 0 ? 2 : 3); i++)
            {
                float q = Sat((t - i * .09f) * 1.4f); if (q <= 0 || q >= 1) continue;
                var dir = Ray(.54f + i * 1.93f); var center = Vector2.Zero.Lerp(hero, Sat(q * 2.9f));
                var p = center - dir * 210;
                for (int j = 1; j <= 20; j++)
                {
                    float u = j / 20f; var next = center + dir * (420 * u - 210) + dir.Orthogonal() * (Sin(u * PI) * 61);
                    Beam(p, next, 1 + Sin(PI * u) * 7, Sat(q * 7) * Sat((1 - q) * 2)); p = next;
                }
            }
        }
        Burst(hero, (t - .29f) * 1.43f, 195);
    }
#if GEO_TEST
 internal static async Task Preview(SubViewport vp,string folder){
  vp.Size=new(1280,720);
  var stage=new Node2D();vp.AddChild(stage);
  var hall=new Sprite2D{Texture=GoldRig.Art("hall"),Position=new(640,360),Scale=Vector2.One*(1280f/1672),Modulate=new(.7f,.7f,.75f)};
  stage.AddChild(hall);
  var boss=GoldRig.Create(4);stage.AddChild(boss);boss.Position=new(962,570);
  var guards=new Node2D();stage.AddChild(guards);
  for(int j=0;j<4;j++){var g=GoldRig.Create(j);guards.AddChild(g);g.Position=new(190+300*j,553);}
  var label=new Label{Position=new(68,53),Modulate=new("ffe0a5")};label.AddThemeFontSizeOverride("font_size",33);label.AddThemeConstantOverride("outline_size",10);stage.AddChild(label);
  var header=new Label{Text="磐契    /    第四幕      黄金屋                                    战斗特效预览",Position=new(70,622),Modulate=new("e9d2af")};header.AddThemeFontSizeOverride("font_size",22);stage.AddChild(header);
  var wave=new Sprite2D{Texture=GoldRig.Art("whale"),Scale=Vector2.One*.42f};stage.AddChild(wave);
  int i=0;
  foreach(var (move,caption,form,len) in new (string,string,int,int)[]{("TEAM","铸币长廊    ·    金库门卫",0,49),("TWIN","Ⅰ    水形剑",0,40),("MASK","邪眼解放",0,42),("BOLT","Ⅱ    雷极 · 落雷",1,41),("ARMOR","魔王武装",1,44),("WHALE","Ⅲ    吞天之鲸",2,76)}){
   var fx=new GoldFx(move,form,new Vector2(-678,52),false);stage.AddChild(fx.canvas);fx.canvas.Position=new(962,345);fx.canvas.Draw+=fx.Draw;
   label.Text=caption;guards.Visible=move=="TEAM";boss.Visible=!guards.Visible;
   GoldRig.Find(boss)!.SetFrame(form);
   for(int j=0;j<len;j++){
    float u=(float)j/(len-1);
    fx.t=move=="WHALE"?Sat((u-.47f)*2):Sat((u-.18f)*1.38f);
    fx.canvas.Visible=move!="TEAM"&&fx.t>0&&fx.t<1;
    fx.canvas.QueueRedraw();
    wave.Visible=move=="WHALE";wave.Position=new(602-600*Sat((u-.47f)*7),235+190*Sat((u-.47f)*7));
    wave.Modulate=new Color(1,1,1,.78f*Sat(u*5)*Sat((.68f-u)*5));
    boss.Modulate=move is "MASK" or "ARMOR"?new Color(1,1,1,1-.65f*Sat(u*4)):Colors.White;
    await vp.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
    using var frame=vp.GetTexture().GetImage();
    if(frame.SavePng(System.IO.Path.Combine(folder,$"gold{i++:D3}.png"))!=Error.Ok)throw new Exception("frame");
   }
   fx.canvas.QueueFree();
  }
  GD.Print("[Mint] rendered "+i);
 }
#endif
    internal static async Task Cue(Creature from, Creature? to, string id, int phase)
    {
        var (enabled, low, speed, light) = HeartLogic.MintEffects;
        if (!enabled || NCombatRoom.Instance is not { } room || !room.IsInsideTree()) return;
        try
        {
            var actor = room.GetCreatureNode(from); if (actor == null) return;
            var target = to == null ? actor : room.GetCreatureNode(to) ?? actor;
            if (id == "WHALE" && to != null)
            {
                await WhaleStrikeFx.Play(room, target, speed, light, low);
                return;
            }
            var center = actor.GetBottomOfHitbox().Lerp(actor.GetTopOfHitbox(), .55f);
            var fx = new GoldFx(id, phase, target.GetBottomOfHitbox().Lerp(target.GetTopOfHitbox(), .45f) - center, low);
            var node = fx.canvas; room.AddChild(node); node.GlobalPosition = center;
            node.Modulate = new Color(1, 1, 1, Math.Min(1, light)); node.Draw += fx.Draw;
            bool big = id is "ARMOR" or "MASK" or "WHALE";
            float duration = (big ? 1.32f : .69f) / speed;
            var tween = node.CreateTween(); tween.TweenMethod(Callable.From<float>(v => { fx.t = v; node.QueueRedraw(); }), 0f, 1f, duration);
            tween.TweenCallback(Callable.From(node.QueueFree));
            var timer = room.GetTree().CreateTimer(duration * (big ? .43 : .33));
            await timer.ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
            if (big && GodotObject.IsInstanceValid(room) && room.IsInsideTree()) HeartLogic.MintImpact(room);
        }
        catch (Exception e) { GD.Print("[GeoMod] gold fx: " + e.Message); }
    }
}


