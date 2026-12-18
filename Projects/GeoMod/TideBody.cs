using Godot;
using static System.MathF;
namespace GeoMod;

// Orthographic cetacean rig. Distances are lengths from rostrum to fluke joint.
// Each vertebra integrates a unit tangent; pitching cannot stretch the spine.
internal sealed class TideBody
{
    internal readonly MeshInstance2D Skin = new() { Name = "Pelagic" };
    readonly ArrayMesh mesh = new();
    readonly ShaderMaterial mat = new();
    readonly Godot.Collections.Array buffers = new();
    readonly Vector2[] vertices, uv;
    readonly Color[] colors;
    readonly int[] indices;
    readonly int rings, sides;
    readonly Vector3[] center, tangent, down, side;
    int vi, ii;
    float size, t, roll;
    internal Vector2 Tail => Project(center[rings]);

    static float S(float a, float b, float v) { float f = Math.Clamp((v - a) / (b - a), 0, 1); return f * f * (3 - 2 * f); }
    static Vector2 Project(Vector3 p) => new(p.X, p.Y);
    static readonly float[] depth = [0, .065f, .094f, .115f, .13f, .138f, .14f, .137f, .132f, .124f, .116f, .106f, .096f, .083f, .071f, .06f, .048f, .039f, .031f, .025f, .022f];
    static float Radius(float s)
    {
        float x = Math.Clamp(s * 20, 0, 20); int i = Math.Min(19, (int)x);
        return Mathf.Lerp(depth[i], depth[i + 1], i == 0 ? Sqrt(x) : x - i);
    }
    internal TideBody(bool low, float water, float height)
    {
        rings = low ? 36 : 72; sides = low ? 12 : 24;
        center = new Vector3[rings + 1]; tangent = new Vector3[rings + 1]; down = new Vector3[rings + 1]; side = new Vector3[rings + 1];
        int count = (rings + 1) * (sides + 1) + 5 * 25 * 5;
        vertices = new Vector2[count]; uv = new Vector2[count]; colors = new Color[count]; indices = new int[(rings * sides + 5 * 24 * 4) * 6];
        buffers.Resize((int)Mesh.ArrayType.Max);
        mat.Shader = sharedShader ??= new Shader { Code = Ocean };
        mat.SetShaderParameter("surface_y", water); mat.SetShaderParameter("height", height);
        Skin.Mesh = mesh; Skin.Material = mat;
    }
    void Vertex(Vector3 p, float x, float y, float type, float light, float bank)
    {
        vertices[vi] = Project(p); uv[vi] = new(x, y); colors[vi] = new(type, light, bank, 1); vi++;
    }
    void Quad(int stride)
    {
        int a = vi - stride - 2, b = a + 1, c = a + stride, d = c + 1;
        indices[ii++] = a; indices[ii++] = c; indices[ii++] = b; indices[ii++] = b; indices[ii++] = c; indices[ii++] = d;
    }
    internal void Pose(Vector2 nose, float length, float time)
    {
        size = length; t = time; vi = ii = 0;
        center[0] = new(nose.X, nose.Y, 0);
        // A deep downstroke, recovery at the apex, then an accelerating dive.
        roll = .12f + .46f * S(.12f, .47f, t) - .83f * S(.48f, .77f, t) + .42f * S(.77f, .98f, t);
        for (int i = 0; i <= rings; i++)
        {
            float u = i / (float)rings;
            float lag = t - .365f * u;
            float pitch = .85f - 1.79f * S(.12f, .65f, lag) - .26f * S(.68f, .93f, lag);
            float kick = Sin(Tau * (1.50f * t - .76f * u + .055f));
            pitch += kick * (.028f + .68f * Pow(u, 2.55f)) - .47f * S(.78f, 1, u) * S(.70f, .86f, t);
            float yaw = .23f * Sin(6 * t - 2.5f * u);
            var n = new Vector3(Cos(pitch) * Cos(yaw), Sin(pitch) * Cos(yaw), Sin(yaw));
            tangent[i] = n;
            var vertical = new Vector3(-Sin(pitch), Cos(pitch), 0);
            var lateral = n.Cross(vertical);
            float bank = roll + .16f * Sin(7 * t - 4 * u);
            down[i] = vertical * Cos(bank) - lateral * Sin(bank);
            side[i] = lateral * Cos(bank) + vertical * Sin(bank);
            if (i > 0) center[i] = center[i - 1] + (n + tangent[i - 1]).Normalized() * (length / rings);
        }
        Fin(-1, false); Dorsal(); Fin(-1, true); Fin(1, true);
        for (int i = 0; i <= rings; i++)
        {
            float u = i / (float)rings, r = Radius(u) * length;
            var vertical = new Vector3(-tangent[i].Y, tangent[i].X, 0).Normalized();
            var lateral = tangent[i].Cross(vertical);
            float bank = side[i].Dot(vertical);
            for (int j = 0; j <= sides; j++)
            {
                float v = j / (float)sides, a = (v - .5f) * PI;
                var p = center[i] + r * (vertical * Sin(a) + lateral * Cos(a) * .89f);
                Vertex(p, u, v, 0, 1, .5f + .45f * bank);
                if (i > 0 && j > 0) Quad(sides + 1);
            }
        }
        Fin(1, false);
        if (mesh.GetSurfaceCount() != 0) mesh.ClearSurfaces();
        buffers[(int)Mesh.ArrayType.Vertex] = vertices; buffers[(int)Mesh.ArrayType.TexUV] = uv;
        buffers[(int)Mesh.ArrayType.Color] = colors; buffers[(int)Mesh.ArrayType.Index] = indices;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, buffers);
        mat.SetShaderParameter("beat", t);
    }
    void Fin(int sign, bool fluke)
    {
        int k = fluke ? rings : rings / 3;
        var f = tangent[k]; var d = down[k]; var z = side[k];
        float flick = Sin(Tau * (t * 1.5f - .705f));
        float stroke = Sin(8.5f * t - .8f + sign * .42f);
        if (fluke)
        {
            float twist = .79f + .23f * Sin(9 * t - 1.1f);
            z = tangent[k].Cross(new Vector3(-tangent[k].Y, tangent[k].X, 0).Normalized());
            z = z.Rotated(f, -twist); d = z.Cross(f);
        }
        for (int i = 0; i <= 24; i++)
        {
            float u = i / 24f;
            var p = center[k];
            if (fluke)
            {
                p += size * (sign * z * (u * .245f - .009f * (1 - u)) + f * (.012f + .162f * u * u) + d * (.058f * flick * u * u));
            }
            else
            {
                float sweep = .225f + .07f * stroke;
                p += size * (f * (sweep * u + .065f * u * u) + d * (.025f + (.22f - .085f * stroke) * Sin(1.46f * u)) +
                    z * (sign * (.097f + .18f * u)));
            }
            float chord = fluke ? .039f * (1 - u) + .065f * Pow(Max(0, Sin(PI * u)), .77f) : .049f * (1 - u) + .039f * Sin(PI * u);
            var edge = fluke ? f : (f * .78f - d * .63f);
            for (int j = 0; j <= 4; j++)
            {
                float v = j * .25f;
                Vertex(p + size * chord * ((2 * v - 1) * edge + .13f * Sin(v * PI) * d), u, v, fluke ? .8f : .5f, sign < 0 ? .69f : 1, .5f);
                if (i > 0 && j > 0) Quad(5);
            }
        }
    }
    void Dorsal()
    {
        int k = (int)(rings * .68f);
        for (int i = 0; i <= 24; i++)
        {
            float u = i / 24f;
            var p = center[k] + size * (tangent[k] * (.092f * u * u) - down[k] * (.045f + .10f * u));
            for (int j = 0; j <= 4; j++)
            {
                Vertex(p + size * (j - 2) * .056f * Pow(1 - u, 2) * tangent[k], u, j * .25f, .5f, .85f, .5f);
                if (i > 0 && j > 0) Quad(5);
            }
        }
    }
    static Shader? sharedShader;
    const string Ocean = """
shader_type canvas_item;
render_mode unshaded;
uniform float surface_y;
uniform float height;
uniform float beat;
varying vec3 info;
varying float y;
void vertex(){info=COLOR.rgb;y=VERTEX.y;COLOR=vec4(1.0);}
float hash(vec2 p){return fract(sin(dot(p,vec2(41.3,218.1)))*4518.6);}
float line(float v,float w){return exp(-abs(v)*w);}
void fragment(){
 float x=UV.x;
 float v=UV.y;
 float edge=min(v,1.-v);
 float bank=(info.b-.5)*.55;
 float lat=v-bank;
 float r=sin(v*3.14159);
 float wave=sin(16.*x-5.*beat+3.*v)*.034+cos(29.*x+6.*beat)*.013;
 float stripe=lat-.515-.06*sin(3.14*x);
 vec3 ice=vec3(.8,1.,1.);
 vec3 c=mix(vec3(.026,.095,.39),vec3(.03,.64,.95),smoothstep(.1,.72,lat+wave));
 c+=vec3(.015,.18,.22)*sin(3.14*r);
 float light=line(stripe+wave,75.);
 if(info.r<.21){
   float jaw=stripe+.11*(1.-smoothstep(.0,.21,x))-.04*sin(x*9.);
   float belly=smoothstep(-.005,.005,jaw);
   float pleat=sin(115.*(jaw+.12*x*x));
   vec3 ivory=mix(vec3(.16,.65,.93),ice,.43+.35*pleat+.20*sin(19.*x+beat*3.));
   c=mix(c,ivory,belly*(1.-smoothstep(.35,.79,x)));
   c+=ice*.8*line(jaw,220.)*(1.-smoothstep(.18,.6,x));
   float ridge=lat-.44-.067*sin(10.*x+1.)+wave;
   c+=vec3(.1,.58,.77)*line(ridge,68.)*smoothstep(.18,.38,x);
   light*=smoothstep(.21,.48,x);
 }else{
   c=mix(vec3(.015,.15,.58),vec3(.1,.91,1.),.22+.63*v+.13*sin(8.*x+v*4.));
   light=line(v-.35+.11*sin(4.*x+beat*6.),42.);
 }
 vec2 p=vec2(x*4.,v)+wave*vec2(.4,1.);
 float a=sin(8.*p.x-4.*beat+sin(13.*p.y+5.*beat))+sin(21.*p.y+sin(6.*p.x-5.*beat));
 float b=sin(p.x*13.+beat*8.+3.*p.y)+cos(30.*p.y-6.*beat);
 c+=vec3(.36,.7,.85)*(.55*line(a,13.)+.26*line(b,18.))*smoothstep(.13,.58,x);
 float foam=v+.039*sin(x*33.+beat*7.)+.018*sin(53.*x-11.*beat+v*8.);
 float veins=line(foam-.145-.036*sin(x*18.-beat*6.),87.)+.66*line(foam-.215,140.);
 c+=vec3(.39,.83,.99)*veins*(.6+.4*cos(x*25.-beat*5.));
 c+=ice*light*.83;
 c+=vec3(.08,.45,.69)*line(edge,15.);
 c=mix(c,ice,.98*(1.-smoothstep(.019,.079,edge)));
 vec2 cell=UV*vec2(97.,34.);
 float h=hash(floor(cell));
 c+=ice*(1.-smoothstep(.01,.18,length(fract(cell)-.5)))*step(.82,h)*(.55+.45*sin(beat*21.+h*75.));
 if(info.r<.21){
   vec2 eye=vec2((x-.188)*3.55,lat-.415+(x-.188)*1.3);
   float e=length(eye*vec2(.62,1.25));
   c=mix(c,vec3(.018,.045,.26),1.-smoothstep(.038,.055,e));
   c+=ice*(1.-smoothstep(.014,.027,e))+vec3(.1,.48,.65)*line(e,21.);
   c+=vec3(.25,.76,.99)*line(eye.y,175.)*line(eye.x,7.);
 }
 float depth=(surface_y-y)/height;
 float mask=smoothstep(-.012,.022,depth+.008*sin(x*39.+beat*72.));
 c+=ice*line(depth,37.);
 if(info.r>.2 && info.r<.68)mask*=smoothstep(0.,.13,x); COLOR=vec4(c*info.g,mask*.98*COLOR.a);
}
""";
}


