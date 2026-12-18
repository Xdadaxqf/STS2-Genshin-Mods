global using MegaCrit.Sts2.Core.Models;
global using MegaCrit.Sts2.Core.Entities.Cards;
global using MegaCrit.Sts2.Core.Entities.Players;
global using MegaCrit.Sts2.Core.Entities.Relics;
global using MegaCrit.Sts2.Core.Entities.Potions;
global using MegaCrit.Sts2.Core.Entities.Creatures;
global using MegaCrit.Sts2.Core.GameActions.Multiplayer;
global using MegaCrit.Sts2.Core.Combat;
global using MegaCrit.Sts2.Core.Commands;
global using MegaCrit.Sts2.Core.ValueProps;
global using STS2RitsuLib.Interop.AutoRegistration;
global using STS2RitsuLib.Scaffolding.Content;
using MegaCrit.Sts2.Core.Entities.Characters;
using STS2RitsuLib.Scaffolding.Characters;
using MegaCrit.Sts2.Core.Modding;
using Godot;
namespace GeoMod;
[ModInitializer(nameof(Initialize))]
public static class Entry {
 public static void Initialize(){
  new HarmonyLib.Harmony("GeoMod.StoryArt").CreateClassProcessor(typeof(StoryArt)).Patch();
  STS2RitsuLib.Interop.ModTypeDiscoveryHub.RegisterModAssembly("GeoMod",typeof(Entry).Assembly);
  new HarmonyLib.Harmony("GeoMod.Shop").CreateClassProcessor(typeof(Shop)).Patch();
  new HarmonyLib.Harmony("GeoMod.FakeShop").CreateClassProcessor(typeof(FakeShop)).Patch();
  new HarmonyLib.Harmony("GeoMod.Camp").CreateClassProcessor(typeof(CampSeat)).Patch();
  new HarmonyLib.Harmony("GeoMod.Trial").CreateClassProcessor(typeof(TrialCamp)).Patch();
  GoldRoad.Install(); GD.Print("[GeoMod] registered");
#if GEO_TEST
  if(System.Environment.GetEnvironmentVariable("GEO_RENDER")!=null)
   Callable.From(()=>((SceneTree)Godot.Engine.GetMainLoop()).CreateTimer(8).Timeout+=RigTest.Render).CallDeferred();
  if(System.Environment.GetEnvironmentVariable("GEO_SMOKE")=="1" && (DisplayServer.GetName()=="headless" || System.Environment.GetEnvironmentVariable("GEO_MAP_REPRO")=="1"))
   Callable.From(()=>((SceneTree)Godot.Engine.GetMainLoop()).CreateTimer(12).Timeout+=Smoke.Check).CallDeferred();
#endif
 }
}
[RegisterCharacter]
public sealed partial class Warden:ModCharacterTemplate<Strata,Seals,Flasks>{
 public override string CustomCharacterSelectBgPath=>"res://GeoMod/select.tscn";
 public override bool RequiresEpochAndTimeline=>false;
 public override string CustomCharacterSelectIconPath=>"res://GeoMod/Warden.ctex";
 public override string CustomIconTexturePath=>"res://GeoMod/Face.ctex";
 public override string CustomIconOutlineTexturePath=>CustomIconTexturePath;
 public override string CustomIconPath=>"res://GeoMod/portrait.tscn";
 public override string CustomArmPointingTexturePath=>"res://GeoMod/Point.ctex";
 public override string CustomArmRockTexturePath=>"res://GeoMod/Fist.ctex";
 public override string CustomArmPaperTexturePath=>"res://GeoMod/Paper.ctex";
 public override string CustomArmScissorsTexturePath=>"res://GeoMod/Vee.ctex";
 public override int StartingHp=>120;
 public override int StartingGold=>150;
 public override int MaxEnergy=>4;
 public override CharacterGender Gender=>CharacterGender.Masculine;
 public override Color NameColor=>new("e5b557");
 public override float AttackAnimDelay=>0.12f;
 public override float CastAnimDelay=>0.15f;
 public override List<string> GetArchitectAttackVfx()=>["vfx/vfx_attack_slash"];
 protected override IEnumerable<CardModel> LocalStartingDeck=>[
 ModelDb.Card<GeoStrike>(),ModelDb.Card<GeoStrike>(),ModelDb.Card<GeoStrike>(),ModelDb.Card<GeoStrike>(),
 ModelDb.Card<GeoGuard>(),ModelDb.Card<GeoGuard>(),ModelDb.Card<GeoGuard>(),ModelDb.Card<GeoGuard>(),ModelDb.Card<Spear01>(),ModelDb.Card<Star01>()];
 protected override IEnumerable<RelicModel> LocalStartingRelics=>[ModelDb.Relic<Heart>()];
}
public sealed class Strata:TypeListCardPoolModel{
 public override string Title=>"岩庭";
 public override string EnergyColorName=>"regent";
 public override string CardFrameMaterialPath=>"card_frame_orange";
 public override Color DeckEntryCardColor=>new("e5b557");
 public override bool IsColorless=>false;
}
public sealed class Seals:TypeListRelicPoolModel{public override string EnergyColorName=>"regent";}
public sealed class Flasks:TypeListPotionPoolModel{public override string EnergyColorName=>"regent";}










