using Godot;
using static System.MathF;
namespace GeoMod;
internal sealed partial class GoldRig
{
    static readonly Color Aqua = new("1ccfff"), Indigo = new("9140ff"), Ember = new("ff511f"), Mint = new("24ffcc"), Gold = new("ffbb45");
    static Vector2 Unit(float r) => new(Cos(r), Sin(r));
    static float Clamp01(float f) => Math.Clamp(f, 0, 1);
    static Color Tint(Color c, float a) => new(c, Clamp01(a));
    static Color Gleam(Color c) => c.Lerp(Colors.White, .81f);
    Color Dye => role switch { 0 or 3 => Ember, 1 => score.Id == "HEAL" ? Mint : Aqua, 2 => Indigo, _ => phase == 0 ? Aqua : Indigo };
    bool Lite => HeartLogic.MintEffects.low;
    void Glow(Vector2 p, float r, Color col, float a)
    {
        if (a <= 0 || r < 1) return;
        int n = Lite ? 4 : 9;
        for (int i = n; i > 0; i--) sparks.DrawCircle(p, r * i / n, Tint(col, a * (1.12f - i / (float)n) * 1.35f / n));
    }

    void Beam(Vector2 a, Vector2 b, Color c, float width, float alpha)
    {
        if (alpha <= 0 || width < .05f) return;
        if (!Lite) sparks.DrawLine(a, b, Tint(c, .15f * alpha), width * 5, true);
        sparks.DrawLine(a, b, Tint(c, alpha * .8f), width * 2, true);
        sparks.DrawLine(a, b, Tint(Gleam(c), alpha), width * .68f, true);
    }

    void Star(Vector2 pos, float r, float a, Color c, float twist = 0)
    {
        if (r < .5f || a <= 0) return;
        var v = Unit(twist) * r; var n = v.Orthogonal();
        sparks.DrawColoredPolygon([pos - v, pos - (v + n) * .16f, pos - n, pos + (v - n) * .16f, pos + v, pos + (v + n) * .16f, pos + n, pos + (n - v) * .16f], Tint(c, a));
        sparks.DrawCircle(pos, r * .16f, Tint(Colors.White, a));
    }

    void Ring(Vector2 center, float radius, float skew, float tilt, Color color, float a, float width = 2, float from = 0, float span = Tau)
    {
        if (a < .01f || radius < 1) return;
        int n = Lite ? 32 : 58;
        var path = new Vector2[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float angle = from + i * span / n;
            path[i] = center + new Vector2(radius * Cos(angle), skew * radius * Sin(angle)).Rotated(tilt);
        }
        sparks.DrawPolyline(path, Tint(color, a * .22f), width * 4, true);
        sparks.DrawPolyline(path, Tint(color, a), width * 1.7f, true);
        sparks.DrawPolyline(path, Tint(Gleam(color), a), width * .58f, true);
    }

    void Sigil(Vector2 p, float r, float a, Color c, float rot, int rays)
    {
        Ring(p, r, 1, 0, c, a, 2);
        Ring(p, r * .72f, 1, 0, c, a * .85f, 1.5f);
        for (int j = 0; j < rays; j++)
        {
            float angle = rot + Tau * j / rays;
            var n = Unit(angle); var o = n.Orthogonal();
            var v = p + n * r;
            if (r > 1) sparks.DrawColoredPolygon([v - n * r * .22f, v + o * r * .057f, v + n * r * .18f, v - o * r * .057f], Tint(Gleam(c), a));
            Beam(p + n * r * .73f, p + Unit(angle + 2 * Tau / rays) * r * .73f, c, 1, a * .56f);
            Star(v, 6, a, c, angle);
        }
    }

    void Arc(Vector2 p, float r, float ang, float span, float tilt, float aspect, float thickness, Color c, float a)
    {
        if (a <= 0 || r <= 1) return;
        int n = Lite ? 18 : 35;
        var rim = new Vector2[n + 1]; var inside = new Vector2[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n; var d = Unit(ang + u * span); d.Y *= aspect; d = d.Rotated(tilt);
            rim[i] = p + d * r;
            inside[i] = p + d * (r - thickness * Pow(Max(0, Sin(u * PI)), .65f));
            if (i > 0)
            {
                float f = Sin((i - .5f) / n * PI);
                sparks.DrawColoredPolygon([rim[i - 1], rim[i], inside[i], inside[i - 1]], Tint(c, a * f * .87f));
            }
        }
        sparks.DrawPolyline(rim, Tint(c, .26f * a), 14, true);
        sparks.DrawPolyline(rim, Tint(Gleam(c), a), 3.2f, true);
        sparks.DrawPolyline(inside, Tint(c, a * .7f), 2, true);
    }

    void Bolt(Vector2 start, Vector2 end, Color col, float width, float a, int seed)
    {
        if (a <= 0) return;
        var axis = end - start; var side = axis.Normalized().Orthogonal();
        var prev = start; float tick = Floor(clock * 23);
        for (int j = 1; j <= 13; j++)
        {
            float u = j / 13f;
            var q = start + axis * u + side * (Min(44, axis.Length() * .14f) * Sin(PI * u) * Sin(55.41f * j + seed + tick));
            Beam(prev, q, col, width * (1 - u * .46f), a);
            if (!Lite && j % 3 == 1)
            {
                var fork = q + axis * .074f + side * (54 * Cos(j + seed));
                Beam(q, fork, col, 1.6f, a * .73f); Beam(fork, fork + axis * .115f + side * (31 * Sin(4 * j + tick)), col, 1, a * .53f);
            }
            prev = q;
        }
    }

    void Blast(Vector2 pos, Color c, float t, float r, bool splash = false)
    {
        if (t <= 0 || t >= 1) return;
        float a = 1 - t, k = 1 - a * a;
        Glow(pos, r * .85f, c, a);
        Star(pos, r * .72f * a * a, a, Gleam(c), .18f);
        if (!Lite) Ring(pos, r * .62f * k, .9f, .4f, c, a * a, 4);
        for (int i = 0; i < (Lite ? 13 : 35); i++)
        {
            float rnd = Abs(Sin(13.76f * i + .48f));
            float angle = splash ? -PI * (.03f + .94f * Abs(Sin(2.41f * i))) : i * 2.4f;
            var d = Unit(angle); var p = pos + d * r * k * (.47f + .78f * rnd) + new Vector2(0, t * t * r * .40f);
            Beam(p - d * (r * .23f * a * rnd), p, i % 3 == 0 ? Gleam(c) : c, 1.1f + 2 * rnd, a);
            if (i % 4 == 1) Star(p, (6 + 8 * rnd) * a, a, Gleam(c), i + clock * 3);
            if (splash && i % 2 == 0) sparks.DrawCircle(p, 2.5f + 3 * rnd, Tint(Gleam(c), a));
        }
    }

    void PaintEcho()
    {
        var options = HeartLogic.MintEffects;
        if (dead || !options.enabled || options.low || !score.Melee || elapsed <= 0) return;
        var p = sprite.Position; var sz = sprite.RegionRect.Size * sprite.Scale;
        for (int i = 4; i > 0; i--)
        {
            var v = Travel(Max(0, elapsed - .024f * i));
            float alpha = Clamp01(v.DistanceTo(body.Position) / 90) * (.34f - .057f * i) * options.brightness;
            if (alpha > .02f) echoes.DrawTextureRectRegion(sprite.Texture, new Rect2(v + p - sz / 2, sz), sprite.RegionRect, Tint(Dye, alpha));
        }
    }

    void Paint()
    {
        var opt=HeartLogic.MintEffects;if(dead||!opt.enabled)return;
        sparks.Modulate = new Color(1, 1, 1, Min(1, opt.brightness));
        var s = score; var color = Dye; float t = elapsed;
        var origin = body.Position + new Vector2(0, role < 3 ? -142 : phase == 2 ? -195 : -169);
        if (role == 3 && blades > 0) for (int i = 0; i < blades; i++)
            {
                float v = Tau * i / 3 + clock * 3.5f;
                var p = origin + new Vector2(153 * Cos(v), 51 * Sin(v));
                Arc(p, 31, v, 2.9f, .4f, .64f, 13, Ember, .85f);
                Glow(p, 49, Gold, .56f);
            }
        if (role == 4 && phase == 2 && !Lite)
        {
            for (int j = 0; j < 15; j++)
            {
                float a = (clock * .4f + j * .618f) % 1;
                Star(origin + new Vector2(151 * Sin(61.1f * j + clock * .5f), 128 - 292 * a), 3 + j % 5, Sin(PI * a) * .76f, j % 2 == 0 ? Aqua : Gleam(Indigo), a * 3);
            }
        }
        if (s.Length <= 0)
        {
            if (held == 1 && role == 0) Star(new(-140, -190), 10 + 5 * Sin(clock * 5), .92f, Gold);
            if (held == 0 && role == 2) Bolt(new(65, -335), new(-50, -280), Indigo, 1.4f, .68f, 4);
            if (held == 5 && role == 4) Ring(Vector2.Zero, 161 + 12 * Sin(clock * 3), .25f, 0, Aqua, .57f, 2, clock * 2, 4.7f);
            return;
        }
        float f = Clamp01(t / s.Strike), q = Clamp01((t - s.Strike) / (s.Length - s.Strike));
        float a0 = Smooth(0, .16f, t) * (1 - Smooth(s.Last + .06f, s.Length, t));
        float build = Sin(PI * f * .82f) * (1 - q);
        if (s.Id is "AIM" or "SHOT" or "LOAD" or "WATER" or "HEAL" or "COVER")
        {
            var src = body.Position + (s.Id switch
            {
                "LOAD" => new Vector2(-43, -203),
                "HEAL" => new Vector2(-114, -248),
                "COVER" or "WATER" => new Vector2(-149, -174),
                _ => new Vector2(-139, -192)
            });
            for (int j = 0; j < 11; j++)
            {
                var v = Unit(j * 2.4f + t * 4);
                float u = (j * .618f + t * 2) % 1;
                var p = src + v * (1 - u) * 61;
                Star(p, 2 + 4 * u, a0 * Sin(PI * u), Gleam(color), j);
            }
        }
        var floor = new Vector2(impact.X, floorY);
        var mid = impact;
        if (s.Id is "MASK" or "ARMOR" or "WHALE") return;
        if (s.Id is "MISS" or "EXPOSE" or "BREAK" or "DENT")
        {
            Blast(origin, color, Clamp01(t / s.Length), 120); return;
        }
        if (s.Id is "SHOT" or "WATER" or "COVER" or "HEAL" or "AIM" or "LOAD")
        {
            bool heal = s.Id is "HEAL" or "COVER";
            Vector2 muzzle = s.Id switch { "HEAL" => new(-124, -260), "LOAD" => new(-45, -217), "WATER" or "COVER" => new(-143, -171), _ => new(-135, -194) };
            if (s.Id == "AIM")
            {
                Beam(muzzle, mid, Ember, 1.3f, a0 * .56f);
                Sigil(mid, 99 - 53 * f, a0, Ember, clock * 2, 4);
            }
            if (s.Id is "AIM" or "LOAD") { Glow(muzzle, 41, Gold, build); Star(muzzle, 19, build, Gold, clock * 2); return; }
            float u = Smooth(s.Id == "SHOT" ? .17f : .19f, s.Strike, t);
            Vector2 At(float z) => muzzle.Lerp(mid, z) - new Vector2(0, heal ? Sin(z * PI) * 143 : 0);
            var orb = At(u);
            Glow(muzzle, 69, color, build); Glow(orb, 78, color, a0);
            if (u > 0 && u < 1)
            {
                for (int i = 1; i < 11; i++) Beam(At(Max(0, u - .026f * i)), At(Max(0, u - .026f * (i - 1))), color, 8 - i * .65f, 1 - i * .082f);
                if (role == 1) { Ring(orb, 24, .95f, 0, color, 1, 3); Star(orb, 16, 1, Colors.White, clock * 3); }
                else Star(muzzle, 56, 1 - u, Gold, .16f);
            }
            Blast(mid, color, q, heal ? 116 : 155);
            if (heal) for (int i = -2; i <= 2; i++)
                {
                    var point = mid + new Vector2(i * 37, -q * 110 + 52 * Sin(i * 7));
                    if (s.Id == "HEAL") { Beam(point + Vector2.Left * 11, point + Vector2.Right * 11, Mint, 5, a0 * q * 2); Beam(point + Vector2.Up * 11, point + Vector2.Down * 11, Mint, 5, a0 * q * 2); }
                    else Ring(mid, 128 + 13 * i, .5f, .53f * i, color, a0 * q, 2);
                }
            return;
        }
        if (s.Id is "HIDE" or "LIFT" or "LOCK" or "VEIL" or "CALL")
        {
            if (s.Id == "LIFT")
            {
                var head = body.Position + new Vector2(82, -333);
                Glow(head, 106, Indigo, a0); Bolt(head, head + new Vector2(55, -192), Indigo, 3, a0, 3);
            }
            else
            {
                bool call = s.Id == "CALL", veil = s.Id == "VEIL";
                Sigil(s.Id == "LOCK" ? mid : origin, 150 * Smooth(0, .55f, f), a0 * .72f, color, t * 2, call ? 9 : 6);
                if (s.Id == "LOCK") Bolt(origin, mid, Indigo, 2, a0, 8);
                if (veil) sparks.DrawCircle(origin, 164 * f, Tint(Aqua, .19f * a0));
                for (int i = 0; i < 3; i++) Arc(origin, 135 + i * 23, t * 6 + i * 2.1f, 3.55f, (i - 1) * .68f, veil ? .86f : .45f, 18, call && i % 2 == 0 ? Aqua : color, a0);
                if (call) for (int i = 0; i < 4; i++) Ring(new Vector2(-90, 0), Max(2, (t * 469 - i * 62)), .22f, 0, i % 2 == 0 ? Aqua : Indigo, a0, 3);
            }
            return;
        }
        if (s.Id is "FLASH" or "SURGE") { PaintRiver(s, t); return; }
        if (t < s.Strike)
        {
            if (s.Melee)
            {
                float k = Smooth(.28f, .92f, f);
                for (int i = 0; i < (Lite ? 4 : 13); i++)
                {
                    var p = new Vector2(0, -144 + Sin(i * 1.6f) * 99);
                    Beam(p + destination * (k * (.45f + .24f * Sin(i * 2.3f))), p + destination * k, color, 1 + i % 3, Sin(PI * k) * .61f);
                }
            }
            if (s.Id is "BOLT" or "NIGHT" or "BURST") Sigil(mid, 157 - 76 * f, build, color, t * 3, 8);
            Glow(origin + new Vector2(-80, -57), 85, color, build);
        }
        if (s.Id is "NIGHT" or "BURST" or "WEAVE")
        {
            for (int j = 0; j < 5; j++)
            {
                float age = Clamp01((t - .035f * j) / (s.Strike + .10f));
                if (age <= 0 || age >= 1) continue;
                var c = j % 2 == 0 ? color : Aqua;
                Vector2 Path(float u) => origin.Lerp(mid, u) + new Vector2(0, Sin(PI * u) * (j - 2) * 95);
                for (int segment = 0; segment < 13; segment++)
                {
                    float k = segment / 13f;
                    Beam(Path(Max(0, age - k * .22f)), Path(Max(0, age - (k + .077f) * .22f)), c, 3.6f * (1 - k), 1 - k);
                }
                Star(Path(age), 16, 1, Gleam(c), t * 3);
            }
        }
        if (s.Id == "NIGHT")
        {
            Sigil(origin, 231 * Smooth(0, .4f, t), a0, Indigo, t * 1.7f, 12);
            for (int j = -2; j <= 2; j++)
            {
                float k = Smooth(.2f + j * .026f, .66f, t);
                var p = origin.Lerp(mid, k) + new Vector2(j * 56, -Sin(PI * k) * (250 + j * 47));
                Star(p, 29, a0, j % 2 == 0 ? Aqua : Gleam(Indigo), clock * 2); Glow(p, 42, Indigo, a0);
            }
        }
        for (int i = 0; i < s.Hits; i++)
        {
            float dt = t - s.Strike - i * s.Beat;
            if (dt < -.13f || dt > .55f) continue;
            Color hue = phase == 2 && i % 2 == 1 ? Aqua : color;
            float e = Smooth(-.13f, .012f, dt) * (1 - Smooth(.025f, .31f, dt));
            float age = Clamp01(dt / (s.Heavy ? .45f : .31f));
            bool smash = s.Id is "LAND" or "HAMMER";
            var center = smash ? floor : mid;
            if (s.Id is "BOLT" or "NIGHT" or "LAND" or "HAMMER")
            {
                for (int j = -1; j <= 1; j++)
                {
                    var endpoint = center + new Vector2(j * (s.Id == "NIGHT" ? 103 : 47), 0);
                    Bolt(endpoint + new Vector2(-85 + j * 135, -760), endpoint, phase == 2 && j == 0 ? Aqua : Indigo, j == 0 ? 8 : 3, e, i + j);
                }
                if (smash) for (int j = 0; j < 3; j++) Ring(center, Max(1, age * 392 - j * 34), .2f, 0, hue, e, 5);
            }
            else if (s.Id == "PIERCE")
            {
                if (dt < -.042f) continue; e *= Smooth(-.042f, .006f, dt);
                // Position the lance along the drawn shaft, including the actor's attack pitch.
                var shaft = body.Position + new Vector2(0, -196).Rotated(body.Rotation);
                var d = Unit(body.Rotation + .015f); var normal = d.Orthogonal();
                var tip = shaft - d * 272; center = tip + d * 36;
                float follow = Smooth(-.09f, .045f, dt);
                var end = tip - d * (115 * follow);
                var rear = shaft + d * 12;
                Beam(tip, rear, hue, 4, e);
                for (int j = 0; j < 3; j++)
                {
                    Vector2 prev = rear;
                    for (int k = 1; k <= 24; k++)
                    {
                        float u = k / 24f;
                        float a = u * 9 + Tau * j / 3 - clock * 13;
                        var p = rear.Lerp(end, u) + normal * (Sin(a) * Sin(PI * u) * 21);
                        Beam(prev, p, hue, .38f + 2.3f * Sin(PI * u), e * (.6f + .4f * Cos(a)));
                        if (k % 4 == 0) Star(p, 4 + 3 * Sin(a), e, Gleam(hue), a);
                        prev = p;
                    }
                }
                Beam(tip, end, hue, 7, e);
                { Bolt(rear, end, hue, 5, e, 8); Bolt(shaft, tip + new Vector2(-72, 96), hue, 3, e, 2); }
            }
            else
            {
                float sweep = Smooth(-.135f, .21f, dt);
                float tilt = s.Id switch { "SWEEP" => .04f, "TWIN" => i == 0 ? -.8f : .8f, "CUT" => -1.17f, _ => i * 1.63f + .32f };
                float radius = s.Id == "CUT" ? 286 : s.Id == "BURST" ? 243 : 195;
                if (!Lite)
                {
                    for (int n = 0; n < 22; n++)
                    {
                        float v = PI * (.03f + sweep * .79f + n * .047f);
                        float rand = Sin(n * 17.83f);
                        var vec = new Vector2(Cos(v), .51f * Sin(v)).Rotated(tilt);
                        var p = mid + vec * (radius + 34 + rand * 22 + age * 86);
                        var tangent = new Vector2(-Sin(v), .51f * Cos(v)).Rotated(tilt);
                        Beam(p, p + tangent * (12 + 9 * rand), hue, 1.8f, e * .77f);
                        if (n % 4 == 2) Star(p, 7 + rand * 3, e, Gleam(hue), clock + v);
                    }
                }
                for (int j = 0; j < (Lite ? 1 : 3); j++) Arc(mid, radius + 19 * j, PI * (.03f + sweep * .79f) - .28f * j, PI * 1.07f, tilt, .51f, j == 0 ? 28 : 6, j == 1 && phase == 2 ? Aqua : hue, e * (1 - j * .23f));
                if (phase == 1 || s.Id == "CUT") Bolt(origin, mid, Indigo, 3, e, i);
            }
            Blast(center, hue, age, s.Heavy ? 252 : 137, smash || hue == Aqua);
            if (phase == 2 && s.Heavy) Ring(center, 73 + age * 206, .63f, -.41f, Aqua, e, 3);
        }
    }
}

