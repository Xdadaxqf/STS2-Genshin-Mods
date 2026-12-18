#if HU_TEST
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Map;
namespace HutaoMod;

internal static class TeamChecks{
 static void Require(bool ok,string test){if(!ok)throw new Exception(test);}
 static Player Make(CharacterModel hero,ulong id){var p=Player.CreateForNewRun(hero,UnlockState.all,id);p.InitializeSeed("PLUM07");return p;}
 internal static async Task Run(){
  var w=ModelDb.Character<Walnut>();var iron=ModelDb.Character<MegaCrit.Sts2.Core.Models.Characters.Ironclad>();
  Player[] team=[Make(iron,1),Make(w,2),Make(w,3),Make(iron,4)];
  var a=team[1];var b=team[2];
  ActModel[] acts=[ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>()];
  var run=RunState.CreateForTest(team,acts,seed:"PLUM07");
  foreach(var act in run.Acts)act.GenerateRooms(run);
  var tree=(SceneTree)Godot.Engine.GetMainLoop();
  var stage=new Node2D();tree.Root.AddChild(stage);
  for(int index=0;index<3;index++){
   run.CurrentActIndex=index;
   var act=run.Act;var copy=ActModel.FromSave(act.ToSave());
   var map=new SavedActMap(SerializableActMap.FromActMap(act.CreateMap(run,false)));
   Require(copy.Ancient.Id==act.Ancient.Id&&copy.BossEncounter.Id==act.BossEncounter.Id,"act load");
   var pool=ModelDb.AllSharedEvents.OfType<PlumVisit>().Where(e=>e.IsAllowed(run)).ToList();
   Require(pool.Count==(index==1?3:2),"act pool");
   GD.Print($"[HT] act {index+1} {act.Id} {copy.Ancient.Id} {copy.BossEncounter.Id} events={pool.Count} PASS");
   for(int shift=0;shift<4;shift++){
    for(int seat=0;seat<4;seat++){
     var p=team[(shift+seat)%4];
     var n=NRestSiteCharacter.Create(p,seat);stage.AddChild(n);
     var art=n.GetNodeOrNull<Sprite2D>("HuCamper");
     Require(n.Player==p&&(art!=null)==(p.Character is Walnut),"camp owner");
     if(art!=null){
      var before=art.Position;
      Require(art.GetChild<Sprite2D>(0).Texture.GetHeight()>0&&art.Scale.Y>0,"art");
      n.FlipX();Require(Math.Abs(art.Position.X+before.X)<.01f&&art.Scale.X<0,"mirror");
      n.FlipX();Require(art.Position.IsEqualApprox(before)&&art.Scale.X>0,"restore");
     }
    }
    foreach(var node in stage.GetChildren())node.Free();
   }
  }
  stage.QueueFree();
  GD.Print("[HT] 48 camp seats PASS");
  var h=HatBase.Find(a)!;var q=HatBase.Find(b)!;
  var c=new ThrowingPlayerChoiceContext();
  var state=new CombatState(runState:run);
  foreach(var p in team){p.ResetCombatState();state.AddPlayer(p);}
  var foe=state.CreateCreature(ModelDb.Monster<MegaCrit.Sts2.Core.Models.Monsters.BigDummy>().ToMutable(),CombatSide.Enemy,null);
  state.AddCreature(foe);foe.Monster!.SetUpForCombat();foe.Monster.RollMove(team.Select(p=>p.Creature).ToList());
  foe.SetMaxHpInternal(8000);foe.SetCurrentHpInternal(8000);
  var field=HarmonyLib.AccessTools.Field(typeof(CombatManager),"_turnState");
  var turn=Activator.CreateInstance(field.FieldType,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic,null,[state],null)!;
  HarmonyLib.AccessTools.Property(field.FieldType,"IsInProgress").SetValue(turn,true);field.SetValue(CombatManager.Instance,turn);
  async Task Play<T>(Player p) where T:PlumCard{
   var ca=state.CreateCard<T>(p);var owner=HatBase.Find(p)!;
   var play=new CardPlay{Card=ca,Player=p,Target=ca.TargetType==TargetType.AnyEnemy?foe:null,ResultPile=PileType.Discard,Resources=default,IsAutoPlay=false,PlayIndex=0,PlayCount=1};
   await owner.BeforeCardPlayed(play);await ca.TryPlayTest(c,play);await h.AfterCardPlayed(c,play);await q.AfterCardPlayed(c,play);
  }
  await h.BeforeCombatStart();await q.BeforeCombatStart();
  a.Creature.SetCurrentHpInternal(43);b.Creature.SetCurrentHpInternal(60);
  await Play<ButterflyStep>(a);await Play<SecretSpear>(a);
  Require(h.Dance==1&&q.Dance==0&&a.Creature.Block==8&&b.Creature.Block==0,"dance/hat");
  Require(!state.CreateCard<HT040>(b).IsValidTarget(foe),"ownership");
  await h.BeforeSideTurnEnd(c,a.Creature.Side,[a.Creature]);
  await Play<SecretSpear>(b);await Play<HT043>(a);
  Require(h.Flowers[foe]==2&&q.Flowers[foe]==2&&q.Power[43]==0&&foe.Powers.OfType<Sign1>().Single().Amount==4,"independent marks");
  int hp=foe.CurrentHp;
  for(int i=0;i<2;i++)await h.BeforeSideTurnEnd(c,a.Creature.Side,[a.Creature]);
  Require(hp-foe.CurrentHp==20&&!h.AnyFlower&&q.Flowers[foe]==2&&foe.Powers.OfType<Sign1>().Single().Amount==2,"expiry");
  await Play<SpiritSoothe>(a);Require(a.Creature.CurrentHp==40,"foreign heal");
  await Play<SpiritSoothe>(b);Require(b.Creature.CurrentHp==63&&q.Heals==3&&h.Heals==6,"heal budget");
  await Play<HT049>(a);Require(a.PlayerCombatState!.Hand.Cards.OfType<LittleGhost>().Count()==2&&a.PlayerCombatState.Hand.Cards.OfType<ButterflyVeil>().Count()==1&&h.Veils==1&&q.Veils==0&&b.PlayerCombatState!.Hand.Cards.Count==0,"ghost owner");
  await Play<SecretSpear>(a);await PowerCmd.Remove(foe.Powers.OfType<Sign1>().Single());
  Require(!q.AnyFlower&&!h.AnyFlower,"cleanse");
  Require(h.Paid&&!q.Paid&&a.Creature.Powers.OfType<FarShore>().Any()&&!b.Creature.Powers.OfType<FarShore>().Any(),"half owner");
  b.Creature.SetCurrentHpInternal(22);await Play<HT008>(b);
  Require(q.Paid&&!q.Ready&&h.Ready&&b.Creature.Powers.OfType<LastEmber>().Any()&&!a.Creature.Powers.OfType<LastEmber>().Any(),"ember owner");
  await h.AfterCombatEnd(null!);await q.AfterCombatEnd(null!);
  Require(h.Power[43]==0&&q.Heals==6&&!h.Paid&&!q.Paid&&q.Ready,"cleanup");
  GD.Print("[HT] 2 Walnut ownership PASS");
  field.SetValue(CombatManager.Instance,null);
  var mixed=RunState.CreateForTest([Make(iron,1),Make(w,2),Make(w,3),Make(iron,4)],acts,seed:"PLUMEVENT");
  var rm=RunManager.Instance;rm.SetUpTest(mixed,new MegaCrit.Sts2.Core.Multiplayer.NetSingleplayerGameService());rm.Launch();
  foreach(var ev in ModelDb.AllSharedEvents.OfType<PlumVisit>()){
   mixed.CurrentActIndex=ev switch{LostLetter or SnowChime=>0,PaperPair or OldLedger=>1,_=>2};
   rm.EventSynchronizer.BeginEvent(ev);
   foreach(var p in mixed.Players){
    var entry=rm.EventSynchronizer.GetEventForPlayer(p);
    Require(entry.Owner==p&&!entry.IsShared,"event owner");
    var opt=entry.CurrentOptions.Last();int gold=p.Gold;
    if(ev is LostLetter&&p.Character is Walnut)opt=entry.CurrentOptions.First();
    await opt.Chosen();await opt.Chosen();
    Require(entry.IsFinished&&gold==p.Gold,"event finish");
    if(ev is LostLetter&&p.Character is Walnut)Require(HatBase.Find(p)!.Deliveries==2,"letter");
   }
   GD.Print("[HT] 4 seats "+ev.Id+" PASS");
  }
  GD.Print("[HT] TEAM PASS");
 }
}
#endif


