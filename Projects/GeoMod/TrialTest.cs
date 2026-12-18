#if GEO_TEST
using Godot;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
namespace GeoMod;
internal static class TrialTest {
 internal static async Task Run(){
  Player Hero(ulong id){
   var h=Player.CreateForNewRun(ModelDb.Character<Warden>(),UnlockState.all,id);
   h.InitializeSeed("TRIAL");return h;
  }
  foreach(bool duo in new[]{false,true}){
  var p=Hero(1);var q=Hero(2);
  var run=RunState.CreateForTest(duo?[p,q]:[p]);
  if(duo && RestSiteOption.Generate(q).OfType<TrialOption>().Count()!=1)throw new Exception("missing teammate option");
  for(int i=1;i<=3;i++){
   var opt=RestSiteOption.Generate(p).OfType<TrialOption>().Single();
   GD.Print($"[Trial] {opt.Title.GetFormattedText()} {opt.Description.GetFormattedText()} {opt.Icon.GetSize()}");
   if(!await opt.OnSelect()||await opt.OnSelect())throw new Exception("select");
   p=Player.FromSerializable(p.ToSerializable());q=Hero(2);
   run=RunState.CreateForTest(duo?[p,q]:[p]);
   var seal=p.GetRelic<TrialSeal>()!;
   if(seal.DisplayAmount!=i)throw new Exception("save");
   GD.Print($"[Trial] {seal.Title.GetFormattedText()} {seal.Icon.GetSize()} rank {seal.DisplayAmount}");
   var state=new CombatState(runState:run);
   foreach(var h in run.Players){h.ResetCombatState();state.AddPlayer(h);}
   Creature Dummy(){
    var e=state.CreateCreature(ModelDb.Monster<MegaCrit.Sts2.Core.Models.Monsters.BigDummy>().ToMutable(),CombatSide.Enemy,null);
    state.AddCreature(e);e.Monster!.SetUpForCombat();return e;
   }
   var e=Dummy();int hp=e.MaxHp;
   await seal.BeforeCombatStartLate();await seal.AfterCreatureAddedToCombat(e);
   var summon=Dummy();await seal.AfterCreatureAddedToCombat(summon);
   foreach(var t in new[]{e,summon}){
    GD.Print($"[Trial] {hp} -> {t.CurrentHp}/{t.MaxHp} str={t.GetPower<StrengthPower>()?.Amount} plating={t.GetPower<PlatingPower>()?.Amount}");
    if(t.MaxHp!=hp+decimal.Ceiling(hp*.35m)||t.CurrentHp!=t.MaxHp||(t.GetPower<StrengthPower>()?.Amount??0)!=(i>=2?2:0)||(t.GetPower<PlatingPower>()?.Amount??0)!=(i>=2?(duo?15:5):0))throw new Exception("enemy");
   }
   foreach(var h in run.Players)if((h.Creature.GetPower<WeakPower>()?.Amount??0)!=(i==3?1:0)||(h.Creature.GetPower<VulnerablePower>()?.Amount??0)!=(i==3?2:0))throw new Exception("debuff");
  }
  if(RestSiteOption.Generate(p).OfType<TrialOption>().Any()||await new TrialOption(p).OnSelect())throw new Exception("cap");
  }
  Player Iron(ulong id){
   var h=Player.CreateForNewRun(ModelDb.Character<MegaCrit.Sts2.Core.Models.Characters.Ironclad>(),UnlockState.all,id);
   h.InitializeSeed("TRIAL");return h;
  }
  TrialOption Button(Player h)=>RestSiteOption.Generate(h).OfType<TrialOption>().Single();
  var solo=Iron(1);
  RunState.CreateForTest([solo]);
  if(!await Button(solo).OnSelect()||TrialCamp.Rank(solo)!=1)throw new Exception("solo");
  foreach(bool reverse in new[]{false,true}){
   var team=new[]{Iron(1),Iron(2),Iron(3),Iron(4)};
   RunState.CreateForTest(team);
   var buttons=team.Select(Button).ToArray();
   int n=0;
   foreach(var b in reverse?buttons.Reverse():buttons){
    if(await b.OnSelect()!=(n++<3))throw new Exception("team cap");
   }
   var restored=team.Select(h=>Player.FromSerializable(h.ToSerializable())).ToArray();
   RunState.CreateForTest(restored);
   if(restored[0].GetRelic<TrialSeal>()?.DisplayAmount!=3 ||
      restored.Sum(h=>h.Relics.OfType<TrialSeal>().Count())!=1 ||
      restored.Any(h=>RestSiteOption.Generate(h).OfType<TrialOption>().Any()))throw new Exception("team reload");
  }
  var first=Iron(1);var old=Hero(2);
  RunState.CreateForTest([first,old]);
  await RelicCmd.Obtain<TrialSeal>(old);
  first=Player.FromSerializable(first.ToSerializable());old=Player.FromSerializable(old.ToSerializable());
  RunState.CreateForTest([first,old]);
  if(!await Button(first).OnSelect()||old.GetRelic<TrialSeal>()?.DisplayAmount!=2||first.GetRelic<TrialSeal>()!=null)throw new Exception("legacy");
  GD.Print("[TrialCamp] solo Ironclad, four non-Wardens both orders, saved second seat PASS");
  var hero=Iron(1);
  var guest=Player.CreateForNewRun(ModelDb.Character<MegaCrit.Sts2.Core.Models.Characters.Ironclad>(),UnlockState.all,2);
  guest.InitializeSeed("TRIAL");
  var mixed=RunState.CreateForTest([hero,guest]);
  var rm=RunManager.Instance;
  rm.SetUpTest(mixed,new MegaCrit.Sts2.Core.Multiplayer.NetSingleplayerGameService());
  rm.Launch();
  for(int rank=0;rank<=3;rank++){
   if(rank>0&&!await Button(rank==2?hero:guest).OnSelect())throw new Exception("reward rank");
   foreach(var player in mixed.Players){
    var custom=await RewardsCmd.GenerateCustom(player,[new GoldReward(4,player)]);
    if(custom.Rewards.Count!=1)throw new Exception("custom");
    foreach(var enc in new EncounterModel[]{ModelDb.Encounter<MintGuard>(),ModelDb.Encounter<DebtGate>(),ModelDb.Encounter<DuelGold>()}){
     var room=new CombatRoom(enc.ToMutable(),mixed);
     var set=new RewardsSet(player).WithRewardsFromRoom(room);
     var original=set.Rewards.ToArray();
     await set.GenerateWithoutOffering();await set.GenerateWithoutOffering();
     var extra=set.Rewards.Except(original).ToList();
     var cards=extra.OfType<CardReward>().ToArray();
     int gold=extra.OfType<GoldReward>().Sum(x=>x.Amount);
     int expected=rank<3?0:enc is MintGuard?30:enc is DebtGate?60:100;
     GD.Print($"[TrialRewards] {player.Character.Id} {rank} {room.RoomType} base={original.Length} cards={cards.Length} relic={extra.OfType<RelicReward>().Count()} potion={extra.OfType<PotionReward>().Count()} gold={gold}");
     if(original.Length==0||original.Except(set.Rewards).Any()||extra.Any(x=>!x.IsPopulated)||
        cards.Length!=(rank==0?0:rank==1?1:3)||cards.Any(x=>x.Cards.Count()!=3||x.Cards.Any(c=>c.Owner!=player))||
        extra.OfType<RelicReward>().Count()!=(rank>=2?1:0)||extra.OfType<PotionReward>().Count()!=(rank==3?1:0)||gold!=expected)
        throw new Exception("trial reward mismatch");
    }
   }
  }
  GD.Print("[Trial] PASS");
 }
}
#endif
