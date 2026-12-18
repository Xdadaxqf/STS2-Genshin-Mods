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
namespace RaidenMod;
[ModInitializer(nameof(Initialize))]
public static class Entry {
 public static void Initialize(){
  new HarmonyLib.Harmony("RaidenMod.StoryArt").CreateClassProcessor(typeof(StoryArt)).Patch();
  STS2RitsuLib.Interop.ModTypeDiscoveryHub.RegisterModAssembly("RaidenMod",typeof(Entry).Assembly);


  new HarmonyLib.Harmony("RaidenMod.Merchant").CreateClassProcessor(typeof(Shop)).Patch();
  new HarmonyLib.Harmony("RaidenMod.FakeShop").CreateClassProcessor(typeof(FakeShop)).Patch();
  new HarmonyLib.Harmony("RaidenMod.Camp").CreateClassProcessor(typeof(CampSeat)).Patch();
  DreamRoad.Install();
#if DREAM_TEST
  Callable.From(()=>((SceneTree)Godot.Engine.GetMainLoop()).CreateTimer(10).Timeout+=DreamTest.Run).CallDeferred();
#endif
  GD.Print("[RaidenMod] registered");

 }
}
[RegisterCharacter]
public sealed partial class Narukami:ModCharacterTemplate<StormCards,StormRelics,StormFlasks>{
 public override string CustomCharacterSelectBgPath=>"res://RaidenMod/select.tscn";
 public override string CustomArmPointingTexturePath=>"res://RaidenMod/ArmPoint.ctex";
 public override string CustomArmRockTexturePath=>"res://RaidenMod/ArmRock.ctex";
 public override string CustomArmPaperTexturePath=>"res://RaidenMod/ArmPaper.ctex";
 public override string CustomArmScissorsTexturePath=>"res://RaidenMod/ArmScissors.ctex";
 public override bool RequiresEpochAndTimeline=>false;
 public override string CustomCharacterSelectIconPath=>"res://RaidenMod/Narukami.ctex";
 public override string CustomIconTexturePath=>"res://RaidenMod/Face.ctex";
 public override string CustomIconOutlineTexturePath=>CustomIconTexturePath;
 public override string CustomIconPath=>"res://RaidenMod/portrait.tscn";




 public override int StartingHp=>74;
 public override int StartingGold=>99;
 public override int MaxEnergy=>4;
 public override CharacterGender Gender=>CharacterGender.Feminine;
 public override Color NameColor=>new("bb93ff");
 public override float AttackAnimDelay=>0.12f;
 public override float CastAnimDelay=>0.15f;
 public override List<string> GetArchitectAttackVfx()=>["vfx/vfx_attack_slash"];
 protected override IEnumerable<CardModel> LocalStartingDeck=>[
 ModelDb.Card<ThunderStrike>(),ModelDb.Card<ThunderStrike>(),ModelDb.Card<ThunderStrike>(),ModelDb.Card<ThunderStrike>(),
 ModelDb.Card<ThunderGuard>(),ModelDb.Card<ThunderGuard>(),ModelDb.Card<ThunderGuard>(),ModelDb.Card<ThunderGuard>(),ModelDb.Card<OpenEye>(),ModelDb.Card<Naginata>()];
 protected override IEnumerable<RelicModel> LocalStartingRelics=>[ModelDb.Relic<Musou>()];
}
public sealed class StormCards:TypeListCardPoolModel{
 public override string Title=>"一心净土";
 public override string EnergyColorName=>"necrobinder";
 public override string CardFrameMaterialPath=>"card_frame_purple";
 public override Color DeckEntryCardColor=>new("bb93ff");
 public override bool IsColorless=>false;
}
public sealed class StormRelics:TypeListRelicPoolModel{public override string EnergyColorName=>"necrobinder";}
public sealed class StormFlasks:TypeListPotionPoolModel{public override string EnergyColorName=>"necrobinder";}


