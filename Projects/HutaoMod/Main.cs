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
namespace HutaoMod;
[ModInitializer(nameof(Initialize))]
public static class Entry {
 public static void Initialize(){

  STS2RitsuLib.Interop.ModTypeDiscoveryHub.RegisterModAssembly("HutaoMod",typeof(Entry).Assembly);





  var h=new HarmonyLib.Harmony("HutaoMod.Scenes");
  foreach(var t in new[]{typeof(Shop),typeof(FakeShop),typeof(CampSeat),typeof(FlowerTarget),typeof(LifePreview)})h.CreateClassProcessor(t).Patch();
#if HU_TEST
  Callable.From(()=>((SceneTree)Godot.Engine.GetMainLoop()).CreateTimer(10).Timeout+=Probe.Test).CallDeferred();
#endif
  GD.Print("[HutaoMod] registered");

 }
}
[RegisterCharacter]
public sealed partial class Walnut:ModCharacterTemplate<PlumCards,PlumRelics,PlumFlasks>{
 public override string CustomCharacterSelectBgPath=>"res://HutaoMod/select.tscn";




 public override bool RequiresEpochAndTimeline=>false;
 public override string CustomCharacterSelectIconPath=>"res://HutaoMod/Walnut.ctex";
 public override string CustomIconTexturePath=>"res://HutaoMod/Face.ctex";
 public override string CustomIconOutlineTexturePath=>CustomIconTexturePath;
 public override string CustomIconPath=>"res://HutaoMod/portrait.tscn";




 public override int StartingHp=>80;
 public override int StartingGold=>99;
 public override int MaxEnergy=>3;
 public override CharacterGender Gender=>CharacterGender.Feminine;
 public override Color NameColor=>new("ed6754");
 public override float AttackAnimDelay=>0.12f;
 public override float CastAnimDelay=>0.15f;
 public override List<string> GetArchitectAttackVfx()=>["vfx/vfx_attack_slash"];
 protected override IEnumerable<CardModel> LocalStartingDeck=>[
 ModelDb.Card<PlumStrike>(),ModelDb.Card<PlumStrike>(),ModelDb.Card<PlumStrike>(),ModelDb.Card<PlumStrike>(),
 ModelDb.Card<PlumGuard>(),ModelDb.Card<PlumGuard>(),ModelDb.Card<PlumGuard>(),ModelDb.Card<ButterflyStep>(),ModelDb.Card<SecretSpear>(),ModelDb.Card<SpiritSoothe>()];
 protected override IEnumerable<RelicModel> LocalStartingRelics=>[ModelDb.Relic<PlumHat>()];
}
public sealed class PlumCards:TypeListCardPoolModel{
 public override string Title=>"往生堂";
 public override string EnergyColorName=>"ironclad";
 public override string CardFrameMaterialPath=>"card_frame_red";
 public override Color DeckEntryCardColor=>new("ed6754");
 public override bool IsColorless=>false;
}
public sealed class PlumRelics:TypeListRelicPoolModel{public override string EnergyColorName=>"ironclad";}
public sealed class PlumFlasks:TypeListPotionPoolModel{public override string EnergyColorName=>"ironclad";}





