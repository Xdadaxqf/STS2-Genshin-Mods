using Godot;
using static System.MathF;
namespace GeoMod;
internal sealed partial class GoldRig
{
    // Each key has a separate foot pivot. Weapons can overhang the nominal atlas cell.
    readonly record struct Key(int x, int y, int right, int bottom, int pivot, int foot, float scale);
    static readonly Dictionary<string, Key[]> frames = new()
    {
        ["tide"] = [
       new(72,65,501,499,265,489,.79f), new(556,18,946,500,741,489,.80f), new(946,94,1535,500,1270,490,.8f),
    new(5,522,503,1016,277,1000,.80f),new(503,675,1013,1018,783,1000,.82f),new(1050,516,1534,1012,1287,1001,.75f)],
        ["lance"] = [
      new(112,1,452,498,244,489,.85f),new(506,15,956,498,768,489,.86f),new(956,114,1535,498,1300,490,.86f),
      new(1,554,505,1016,250,988,.86f),new(479,691,1010,1018,761,988,.88f),new(1040,548,1534,1018,1308,988,.86f)],
["volt"] = [
       new(82,165,485,452,239,441,.94f),new(550,8,951,452,740,440,.94f),new(957,106,1536,452,1281,439,.94f),
    new(52,574,508,1014,216,998,.89f),new(564,490,992,981,733,973,.91f),new(1110,453,1515,1015,1273,997,.88f)],
        ["abyss"] = [
       new(120,208,458,508,246,499,1.05f),new(595,0,972,508,764,500,1.02f),new(1020,126,1535,505,1293,497,1.09f),
    new(34,544,508,1023,230,1005,.97f),new(544,715,1018,1022,731,1007,1.1f),new(1056,510,1517,1017,1262,983,.89f)],
        ["shoot"] = [
       new(144,2,421,506,291,495,.57f),new(525,41,980,503,793,491,.59f),new(1073,45,1522,507,1286,492,.59f),
    new(59,540,493,1018,293,999,.57f),new(515,571,1014,1018,811,999,.57f),new(1099,511,1514,1018,1343,1000,.57f)],
        ["melee"] = [
       new(78,0,451,551,236,528,.745f),new(510,197,1012,550,791,526,.756f),new(1049,153,1536,551,1240,528,.745f),
    new(31,665,450,1017,264,989,.865f),new(393,642,1010,1013,760,987,.86f),new(1017,575,1533,1010,1247,990,.89f)]
    };
    const int Cols = 18, Rows = 20;
    readonly Polygon2D suit = new() { Name = "Cloth", TextureFilter = CanvasItem.TextureFilterEnum.Linear };
    readonly Vector2[] rest = new Vector2[(Cols + 1) * (Rows + 1)], uv = new Vector2[(Cols + 1) * (Rows + 1)], points = new Vector2[(Cols + 1) * (Rows + 1)];
    int frameId = -5;
    string sheet = "";
    void BindCloth()
    {
        sprite.Hide(); body.AddChild(suit);
        var faces = new Godot.Collections.Array<int[]>();
        for (int j = 0; j < Rows; j++) for (int i = 0; i < Cols; i++) { int k = j * (Cols + 1) + i; faces.Add([k, k + 1, k + Cols + 2, k + Cols + 1]); }
        suit.Polygons = (Godot.Collections.Array)faces;
    }

    void Pose(int index)
    {
        bool idle = index < 0;
        string atlas = idle ? (role == 4 ? "forms" : "guards") : role switch { 0 or 1 => "shoot", 2 or 3 => "melee", _ => phase switch { 0 => score.Id is "FLASH" or "SURGE" ? "lance" : "tide", 1 => "volt", _ => "abyss" } };
        if (!idle && role is 1 or 3) index += 3;
        if (index != frameId || atlas != sheet)
        {
            sheet = atlas; frameId = index;
            var tex = Art(atlas); sprite.Texture = suit.Texture = tex;
            if (idle)
            {
                float w = tex.GetWidth() / (role == 4 ? 3f : 4f);
                sprite.RegionRect = new Rect2(w * (role == 4 ? phase : role), 0, w, tex.GetHeight());
                float height = role switch { 4 => phase == 2 ? 419 : 351, 3 => 340, 2 => 302, _ => 277 };
                sprite.Scale = Vector2.One * (height / tex.GetHeight()); sprite.Position = new(0, -height / 2);
            }
            else
            {
                var k = frames[atlas][index];
                // The assassin's leading blade and the adjacent crouch occupy different rows.
                int bottom = k.bottom;
                sprite.RegionRect = new Rect2(k.x, k.y, k.right - k.x, bottom - k.y);
                sprite.Scale = Vector2.One * k.scale;
                sprite.Position = (sprite.RegionRect.GetCenter() - new Vector2(k.pivot, k.foot)) * k.scale;
            }
            for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Cols; i++)
                {
                    int k = j * (Cols + 1) + i;
                    var p = new Vector2((float)i / Cols, (float)j / Rows);
                    var rect = sprite.RegionRect;
                    uv[k] = rect.Position + p * rect.Size;
                    if (atlas == "melee" && index == 4 && uv[k].Y > 816) uv[k].X += Max(0, 465 - uv[k].X) * .97f;
                    if (atlas == "melee" && index == 3 && uv[k].Y < 828) uv[k].X -= Max(0, uv[k].X - 403) * .97f;
                    if(atlas=="lance"&&index==3&&uv[k].Y>823)uv[k].X-=Max(0,uv[k].X-468)*.97f;
                    if(atlas=="lance"&&index==4&&uv[k].Y<810)uv[k].X+=Max(0,510-uv[k].X)*.97f;
                    rest[k] = sprite.Position + (uv[k] - rect.GetCenter()) * sprite.Scale;
                }
            suit.UV = uv;
        }
        if (role == 4) { PoseDuel(idle); return; }
        float H = role == 3 ? 340 : 277;
        float rhythm = clock * (role == 1 ? 2.15f : 2.9f) + role;
        float breathing = Sin(rhythm);
        float cast = score.Length > 0 ? Sin(PI * elapsed / score.Length) : 0;
        for (int j = 0; j < rest.Length; j++)
        {
            var p = rest[j]; float x = p.X / H, y = -p.Y / H;
            float spine = Smooth(.12f, .73f, y);
            float chest = spine * (1 - Smooth(.67f, .89f, y));
            p.X += spine * 3.3f * Cos(rhythm) + x * chest * breathing * 6;
            p.Y -= spine * breathing * 3.2f;
            float arm = Smooth(.12f, .43f, -x) * Smooth(.2f, .49f, y);
            if (idle && role != 1) p.Y += arm * Sin(1.42f * rhythm) * 6;
            if (role >= 2)
            {
                float hem = Smooth(.10f, .42f, x) * Smooth(.05f, .26f, y) * (1 - Smooth(.61f, .91f, y));
                p.Y += hem * (Sin(4.4f * clock - 8 * x) * 9 - 15 * cast);
                p.X += hem * Cos(4.4f * clock - 7 * x) * 5;
            }
            points[j] = p;
        }
        suit.Polygon = points;
    }
#if GEO_TEST
 internal static void ValidateMotion(GoldRig r,GoldFoe foe){
  int total=0;
  foreach(var id in foe.MoveStateMachine!.States.Keys){
   int ph=id switch{
    "EDGE" or "RUSH" or "LOCK" or "BOLT" or "PIERCE" or "ARMOR"=>1,
    "LAND" or "WEAVE" or "CUT" or "CALL" or "WHALE" or "BREAK" or "CHAIN" or "NIGHT"=>2,
    _=>0};
   int hits=id switch{"SURGE" or "RUSH" or "WEAVE" or "CLAIM"=>4,"CHAIN"=>3,"TWIN" or "EDGE"=>2,_=>1};
   r.SetFrame(ph);
   var move=EnemyScore.Make(id,hits);
   r.Begin(move,new(-765,-151),0);
   for(int step=0;step<31;step++){
    float t=step*move.Length/30;
    r.Seek(t,t);
    if(!r.body.Position.IsFinite()||r.points.Any(p=>!p.IsFinite()))throw new Exception("invalid rig "+id);
    if(r.sprite.RegionRect.End.X>r.sprite.Texture.GetWidth()||r.sprite.RegionRect.End.Y>r.sprite.Texture.GetHeight())throw new Exception("outside atlas "+id);
   }
   for(int i=0;i<hits;i++){
    float t=move.Strike+i*move.Beat;r.Seek(t,t);
    if(move.Index(t)!=i||r.frameId<0)throw new Exception("invalid beat "+id);
    if(id is "SURGE" or "FLASH" && r.sheet!="lance")throw new Exception("water spear");
   }
   r.Advance((move.Length-move.Last+.025f)/HeartLogic.MintEffects.speed);
   if(r.score.Length>0||r.body.Position.Length()>21)throw new Exception("lost home "+id);
   total++;
  }
  GD.Print("[Choreo] PASS "+foe.Id+" moves="+total);
 }
#endif
}


