#if GEO_TEST
using Godot;
namespace GeoMod;
internal static class RigTest{
 static void Scene(Node2D bg){
  bg.Draw+=()=>{
   var a=new Color("15242d");var b=new Color("647573");
   for(int i=0;i<540;i++)bg.DrawLine(new(0,i),new(960,i),a.Lerp(b,i/540f),1.2f);
   bg.DrawCircle(new(623,152),96,new("e7bd76"));
   for(int j=0;j<3;j++){
    var edge=new List<Vector2>{new(0,540)};
    for(int i=0;i<=32;i++){
     float h=241+73*j+37*MathF.Sin(1.13f*i+j*2)-54*MathF.Sin(i*.49f+j)-65*MathF.Abs(1-i/16f);
     edge.Add(new(i*30,h));edge.Add(new(i*30+14,h+9));
    }
    edge.Add(new(980,540));
    bg.DrawColoredPolygon(edge.ToArray(),new Color("475459").Lerp(new("1d272d"),.47f*j));
   }
   bg.DrawRect(new Rect2(0,413,960,127),new("25262c"));
   for(int i=-2;i<9;i++){
    float x=i*140;
    bg.DrawColoredPolygon([new(x,414),new(x+137,414),new(x+181,512),new(x+42,512)],new Color("393639"));
    bg.DrawLine(new(x,415),new(x+139,415),new("73604a"),2);
   }
   foreach(float x in new[]{266f,739f})
    bg.DrawColoredPolygon(Enumerable.Range(0,48).Select(i=>new Vector2(x+110*MathF.Cos(i*Mathf.Tau/48),453+15*MathF.Sin(i*Mathf.Tau/48))).ToArray(),new("171923"));
   // Stone practice marker.
   var ink=new Color("201d28");
   Vector2[] stone=[new(681,436),new(694,280),new(734,241),new(784,272),new(798,437),new(743,455)];
   bg.DrawColoredPolygon(stone,new("52474a"));bg.DrawPolyline([..stone,stone[0]],ink,6);
   bg.DrawColoredPolygon([new(734,246),new(742,451),new(794,435),new(781,274)],new("362f39"));
   bg.DrawPolyline([new(688,375),new(737,314),new(789,372)],new("b18757"),4);
   bg.DrawPolyline([new(710,361),new(738,331),new(766,361),new(738,392),new(710,361)],new("edb44f"),4);
  };
 }
 internal static async void Render(){
  var tree=(SceneTree)Godot.Engine.GetMainLoop();
  try{
   var folder=System.Environment.GetEnvironmentVariable("GEO_RENDER")!;
   var vp=new SubViewport{Size=new Vector2I(960,540),RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
   tree.Root.AddChild(vp);
   if(System.Environment.GetEnvironmentVariable("HALO_RENDER")=="1"){
    async Task Snap(string name){
     for(int k=0;k<3;k++)await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
     using var img=vp.GetTexture().GetImage();
     img.SavePng(System.IO.Path.Combine(folder,name+".png"));
    }
    var haloBg=new ColorRect{Color=new Color("1c142e"),Size=new(960,540)};vp.AddChild(haloBg);
    var ei=ModelDb.AllCharacters.Single(x=>x.GetType().Name=="Narukami");
    var draw=HarmonyLib.AccessTools.Method(ei.GetType(),"DrawHalo");
    var ring=new Node2D{Position=new(245,270),Scale=new(1.7f,1.7f)};vp.AddChild(ring);
    ring.Draw+=()=>draw.Invoke(null,[ring,5]);
    var actor=(Node2D)HarmonyLib.AccessTools.Method(ei.GetType(),"TryCreateCreatureVisuals").Invoke(ei,null)!;
    actor.Position=new(745,478);actor.Scale=new(1.18f,1.18f);vp.AddChild(actor);
    actor.GetNode<Node2D>("Visuals/Ring").SetMeta("count",9);
    await Snap("halo");actor.QueueFree();ring.QueueFree();haloBg.QueueFree();
    foreach(string mod in new[]{"GeoMod","RaidenMod"}){
     var poster=GD.Load<PackedScene>("res://"+mod+"/select.tscn").Instantiate<Control>();vp.AddChild(poster);
     foreach(var size in new[]{new Vector2I(960,540),new Vector2I(800,600),new Vector2I(1260,540)}){
      vp.Size=size;await Snap(mod+size.X);
     }
     poster.QueueFree();
    }
    tree.Quit();return;
   }
   if(System.Environment.GetEnvironmentVariable("EVENT_RENDER")=="1"){await EventPreview.Run(vp,folder);tree.Quit();return;}if(System.Environment.GetEnvironmentVariable("ENEMY_RENDER")=="1"){await GoldRig.Rehearsal(vp,folder);tree.Quit();return;}if(System.Environment.GetEnvironmentVariable("STATUS_RENDER")=="1"){await FoePreview.Render(vp,folder);tree.Quit();return;}
   if(System.Environment.GetEnvironmentVariable("GEO_WHALE_RENDER")=="1"){await WhaleStrikeFx.Preview(vp,folder);tree.Quit();return;}
   if(System.Environment.GetEnvironmentVariable("MINT_RENDER")=="1"){await GoldFx.Preview(vp,folder);tree.Quit();return;}
   if(System.Environment.GetEnvironmentVariable("GEO_FORMS")=="1"){
    var bgForms=new Node2D();vp.AddChild(bgForms);
    bgForms.Draw+=()=>{
     for(int y=0;y<540;y++)bgForms.DrawLine(new(0,y),new(960,y),new Color("19232d").Lerp(new Color("56483e"),y/540f),1.4f);
     foreach(float x in new[]{245f,700f})
      bgForms.DrawColoredPolygon(Enumerable.Range(0,64).Select(i=>new Vector2(x+99*MathF.Cos(i*Mathf.Tau/64),490+9*MathF.Sin(i*Mathf.Tau/64))).ToArray(),new("282223"));
    };
    var poses=new List<SovereignRig>();
    foreach(var card in new CardModel[]{ModelDb.Card<Spear12>(),ModelDb.Card<Pact09>()}){
     var actor=SovereignRig.Create();vp.AddChild(actor);
     actor.Position=new(poses.Count==0?245:700,493);actor.Scale=Vector2.One*1.32f;
     var model=(SovereignRig)SovereignRig.Bind(actor)!.Backend;
     model.Manual=true;SovereignRig.SetForm(actor,card);poses.Add(model);
    }
    for(int frame=-90;frame<192;frame++){
     string? cue=frame switch{0=>"Attack",19=>"Cast",44=>"Guard",65=>"Hurt",80=>"PowerUp",110=>"Turn",150=>"Attack",155=>"Cast",_=>null};
     foreach(var model in poses){
      if(cue!=null)SovereignRig.Signal(model.OwnerNode,cue);
      model.Step(1f/24);
      if(frame<0)continue;
      var visuals=model.OwnerNode.GetNode<Node2D>("Visuals");
      if(visuals.GetNode<Polygon2D>("Coat").Visible||visuals.GetNode<Polygon2D>("Ponytail").Visible||visuals.GetNode<Node2D>("Palm").Modulate.A>.001f)
       throw new Exception($"base outfit visible at {frame}");
      var pose=visuals.GetNode<Polygon2D>(model==poses[0]?"WarPose":"PatronPose");
      if(!pose.Visible||visuals.GetNode<Polygon2D>("Back").Visible||Math.Abs(pose.Modulate.A-1)>.001f)
       throw new Exception($"form opacity at {frame}");
     }
     if(frame<0)continue;
     await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
     using var shot=vp.GetTexture().GetImage();
     if(shot.SavePng(System.IO.Path.Combine(folder,$"pose{frame:D3}.png"))!=Error.Ok)throw new Exception("pose render failed");
    }
    GD.Print("[Rig] 192 pose frames passed");
    var test=poses[0];
    foreach(CardModel change in new CardModel[]{ModelDb.Card<Pact09>(),ModelDb.Card<Spear12>()}){
     SovereignRig.SetForm(test.OwnerNode,change);
     SovereignRig.Signal(test.OwnerNode,"Turn");
     for(int k=0;k<36;k++){
      test.Step(1f/24);
      var v=test.OwnerNode.GetNode<Node2D>("Visuals");
      if(v.GetNode<Polygon2D>("Coat").Visible||v.GetNode<Polygon2D>("Back").Visible||
         !v.GetNode<Polygon2D>(change is Spear12?"WarPose":"PatronPose").Visible)
       throw new Exception($"switch failed at {k}");
      if(k==0)await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
     }
    }
    GD.Print("[Rig] both form switches passed");
    tree.Quit();return;
   }
   var bg=new Node2D();Scene(bg);vp.AddChild(bg);
   for(int i=0;i<720;i++){

    var set=PalmSeal.Layout(.05f*i,.5f+.5f*MathF.Cos(i*.05f)).ToArray();
    if(set.Length!=27||set.Any(a=>!set.Any(b=>(a.C+b.C).Length()<.0001f&&a.U==b.U&&a.V==b.V&&a.W==b.W&&a.Light==b.Light)))throw new Exception("asymmetric knot");
    foreach(var v in new[]{Vector3.Right,Vector3.Down,Vector3.Back})if(set.Max(q=>q.C.Dot(v))<.76f)throw new Exception("flat knot");
   }
   GD.Print("[Rig] 720 symmetry and separation checks passed");
   var hero=ModelDb.Character<Warden>();
   try{await UpgradeTest.Run(hero);}catch(Exception ex){GD.Print("[Upgrade] error "+ex);}
   GD.Print("[Poster] "+hero.CharacterSelectBg);
   var panel=ResourceLoader.Load<PackedScene>(hero.CharacterSelectBg).Instantiate<Control>();
   vp.AddChild(panel);
   for(int j=0;j<60;j++){
    await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
    using var img=vp.GetTexture().GetImage();
    img.SavePng(System.IO.Path.Combine(folder,$"poster{j:D3}.png"));
   }
   panel.QueueFree();
   var rig=hero.CreateVisuals();
   GD.Print("[Rig] "+hero.Title.GetFormattedText()+" "+rig.Name);
   rig.Position=new(266,453);rig.Scale=Vector2.One*1.06f;
   vp.AddChild(rig);
   var sm=SovereignRig.Bind(rig)??throw new Exception("rig not bound");
   var backend=(SovereignRig)sm.Backend;backend.Manual=true;
   foreach(string id in "pact pillar quake unyielding absorb jade fortress law heaven meteor gold victory strength defeat".Split()){
    using var stream=HeartLogic.Clip(id);
    if(stream.GetLength()<=.5f)throw new Exception("bad clip "+id);
    GD.Print("[Rig] voice "+id+" "+stream.GetLength());
   }
   var cues=new (int start,string effect,CardModel? card)[]{
    (18,"pillar",ModelDb.Card<Pillar01>()),(63,"pulse",ModelDb.Card<Pillar06>()),
    (108,"jade",ModelDb.Card<Jade01>()),(165,"spear",ModelDb.Card<Spear07>()),
    (212,"crown",ModelDb.Card<Link10>()),(289,"meteor",ModelDb.Card<Meteor>())};
   var active=new List<(int start,GeoStage stage)>();
   for(int i=0;i<424;i++){
    if(i==7)sm.SetTrigger("Attack");
    if(i==108)sm.SetTrigger("Guard");
    if(i==378)sm.SetTrigger("Dead");
    if(i==108)backend.ChangeShield(30);
    if(i==191)backend.ChangeShield(18,true);
    if(i==324)backend.ChangeShield(0,true);
    foreach(var (start,effect,card) in cues.Where(v=>v.start==i)){
     if(effect=="crown")SovereignRig.Crown(rig,true);
     if(effect!="jade")sm.SetTrigger(HeartLogic.ActionFor(effect));
     if(card!.Rarity==CardRarity.Rare){
      var cut=new GeoStage("finisher",Vector2.Zero){Portrait=card.Portrait};vp.AddChild(cut.Layer);cut.Layer.Position=rig.Position;active.Add((start,cut));
     }
     foreach(var (fx,point,wait) in CardScore.Sequence(card!.GetType().Name,[new(473,-100)])){
     var stage=new GeoStage(fx,point,false,((GeoCard)card).BaseHits);
     vp.AddChild(stage.Layer);stage.Layer.Position=rig.Position;stage.Layer.Modulate=new Color(1,1,1,.85f);
     active.Add((start+(int)MathF.Round(24*wait),stage));}
     GD.Print($"[Rig] cue {i} {effect} {sm.Current?.Id} "+HeartLogic.Cue(card,effect=="spear",""));
    }
    foreach(var (start,stage) in active)stage.Update((i-start)/24f);
    float shock=Math.Clamp(1-(i-308)/7f,0,1);
    if(i>=308)vp.CanvasTransform=new Transform2D(0,new Vector2(3,12)*shock*(i%2==0?1:-1));
    backend.Step(1f/24);
    await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
    using var image=vp.GetTexture().GetImage();
    if(image.SavePng(System.IO.Path.Combine(folder,$"demo{i:D3}.png"))!=Error.Ok)throw new Exception("render failed");
   }
   GD.Print("[Rig] final "+sm.Current?.Id);
   rig.Visible=false;bg.Visible=false;
   var close=new Node2D();
   close.Draw+=()=>{
    close.DrawRect(new Rect2(0,0,960,540),new Color("25202a"));
    GeoStar.Draw(close,new(480,270),145,.8f,.78f);
   };
   vp.AddChild(close);
   await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
   using var detail=vp.GetTexture().GetImage();
   detail.SavePng(System.IO.Path.Combine(folder,"seal.png"));

   if(System.Environment.GetEnvironmentVariable("GEO_SEAL_ONLY")=="1"){sm.Dispose();vp.QueueFree();tree.Quit();return;}
   close.Visible=false;
   bg.Visible=true;rig.Visible=true;backend.ChangeShield(0);SovereignRig.Crown(rig,false);
   foreach(var pair in active)pair.stage.Layer.QueueFree();
   for(int pose=0;pose<35;pose++)backend.Step(.04f);
   var samples=hero.CardPool.AllCards.Cast<GeoCard>().OrderBy(m=>m.GetType().Name).ToArray();
   var hashes=new HashSet<string>();
   foreach(var card in samples){
    string id=card.GetType().Name;
    var tex=card.Portrait;
    if(tex==null||tex.GetWidth()<330||tex.GetHeight()<235)throw new Exception("missing art: "+id);
    {
     using var art=tex.GetImage();
     if(!hashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(art.GetData()))))throw new Exception("Duplicate portrait "+id);
     art.SavePng(System.IO.Path.Combine(folder,id+"-card.png"));
    }
    sm.SetTrigger(card is Meteor||card.Type==CardType.Power?"PowerUp":card.Type==CardType.Attack?"Attack":"Cast");
    SovereignRig.Crown(rig,card is Link10);
    backend.ChangeShield(id.StartsWith("Jade")||card is Ward?15:0);
    if(card is Link10)for(int n=0;n<22;n++)backend.Step(.04f);
    var test=CardScore.Sequence(id,[new(473,-100)]).Select(v=>(stage:new GeoStage(v.cue,v.point,false,card.BaseHits),v.wait)).ToArray();
    if(card.Rarity==CardRarity.Rare)test=[..test,(new GeoStage("finisher",Vector2.Zero){Portrait=card.Portrait},0f)];
    foreach(var piece in test){vp.AddChild(piece.stage.Layer);piece.stage.Layer.Position=rig.Position;}
    foreach(float at in new[]{.11f,.29f,.47f,.68f,.94f,1.26f}){
     foreach(var piece in test)piece.stage.Update(at-piece.wait);
     backend.Step(.08f);
     await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
     if(at==.47f){
      using var shot=vp.GetTexture().GetImage();
      shot.SavePng(System.IO.Path.Combine(folder,id+".png"));
     }
    }
    GD.Print($"[CardArt] {id} {card.Title} {test.Length}");
    foreach(var piece in test)piece.stage.Layer.QueueFree();
    backend.ChangeShield(0);SovereignRig.Crown(rig,false);
    for(int n=0;n<16;n++)backend.Step(.08f);
   }
   GD.Print("[Rig] unique portraits "+hashes.Count);
   GD.Print("[Rig] gallery "+samples.Length);
   sm.Dispose();vp.QueueFree();
  }catch(Exception ex){GD.Print("[Rig] FAIL "+ex);}
  tree.Quit();
 }
}
#endif



















