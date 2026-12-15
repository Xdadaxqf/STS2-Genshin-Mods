using Godot;
namespace GeoMod;
internal static class Smoke {
 internal static async void Check(){
  try{
   var w=ModelDb.Character<Warden>();
   var cards=w.CardPool.AllCards.ToArray();
   var relics=w.RelicPool.AllRelics.ToArray();
   var potions=w.PotionPool.AllPotions.ToArray();
   GD.Print($"[GeoTest] {w.Title.GetFormattedText()} hp={w.StartingHp} energy={w.MaxEnergy} deck={w.StartingDeck.Count()} starter={w.StartingRelics.Count} cards={cards.Length} relics={relics.Length} potions={potions.Length}");
   GD.Print("[GeoTest] "+string.Join(",",cards.GroupBy(c=>c.Rarity).Select(g=>g.Key+"="+g.Count())));
   GD.Print("[GeoTest] icon="+w.CharacterSelectIcon.GetSize());
   foreach(var c in cards){
    if(c.Title.Contains("GEO_MOD")||c.Portrait==null)throw new Exception("bad card "+c.Id);
    var m=c.ToMutable();
    m.UpgradeInternal();
   }
   foreach(var r in relics)if(r.Title.GetFormattedText().Contains("GEO_MOD")||r.Icon==null)throw new Exception("bad relic "+r.Id);
   foreach(var p in potions)if(p.Title.GetFormattedText().Contains("GEO_MOD")||p.Image==null)throw new Exception("bad potion "+p.Id);
   GD.Print("[GeoTest] assets and upgrades passed");
   var player=Player.CreateForNewRun(w,MegaCrit.Sts2.Core.Unlocks.UnlockState.all,1);
   player.InitializeSeed("GEOTEST");
   var restored=Player.FromSerializable(player.ToSerializable());
   var heart=restored.GetRelic<Heart>()!;
   heart.BeforeCombatStart().GetAwaiter().GetResult();
   GD.Print($"[GeoTest] save restored deck={restored.Deck.Cards.Count} gold={restored.Gold} draw={heart.ModifyHandDraw(restored,5)}");
   foreach(var card in cards){
    var m=card.ToMutable();
    string before=m.GetDescriptionForPile(PileType.None);
    m.UpgradeInternal();
    string after=m.GetDescriptionForPile(PileType.None);
    if(before.Contains("GEO_MOD")||after.Contains("GEO_MOD"))throw new Exception("missing description "+m.Id);
    if(card is GeoStrike or Jade01)GD.Print($"[GeoTest] {m.Title} {before} / {after}");
   }
   GD.Print("[GeoTest] localization passed");
   foreach(var item in cards.Cast<AbstractModel>().Concat(relics).Concat(potions)){
    foreach(var t in Terms.For(item.GetType()).OfType<HoverTip>())
     if(string.IsNullOrEmpty(t.Title)||t.Title.Contains("GEO_MOD")||t.Description.Contains("GEO_MOD")||t.Icon==null)throw new Exception("missing tooltip "+item.Id);
   }
   var sample=ModelDb.Card<Pillar02>().ToMutable();
   GD.Print("[GeoTest] "+sample.GetDescriptionForPile(PileType.None)+" tips="+string.Join(",",sample.HoverTips.OfType<HoverTip>().Select(t=>t.Title)));
   var visual=ResourceLoader.Load<PackedScene>(MegaCrit.Sts2.Core.Nodes.Combat.NCreature.AssetPaths.First()).Instantiate();
   var health=visual.GetNode<Control>("%HealthBar");
   var strip=health.GetNode<MegaCrit.Sts2.Core.Nodes.Combat.NPowerContainer>("%PowerContainer");
   GD.Print("[GeoTest] native status container="+strip.Name);
   visual.Free();
   var host=new MegaCrit.Sts2.Core.Nodes.Combat.NPowerContainer{Size=new Vector2(290,36)};
   ((SceneTree)Godot.Engine.GetMainLoop()).Root.AddChild(host);
   var badges=new BadgeRow(host);
   badges.Update([("Energy",2,"test"),("Jade",15,"test"),("Stance",0,"test")]);
   var row=host.GetNode<Control>("GeoCounters");
   if(row.GetNode<Control>("Stance").Visible||row.GetNode<Control>("Jade").Position.X<=0)throw new Exception("status layout");
   GD.Print("[GeoTest] status row passed");
   var badge=row.GetNode<Control>("Jade");
   badge.EmitSignal(Control.SignalName.MouseEntered);
   if(badges.ActiveTip?.IsInsideTree()!=true)throw new Exception("hover not shown");
   badge.EmitSignal(Control.SignalName.MouseExited);
   if(badges.ActiveTip!=null)throw new Exception("hover not removed");
   GD.Print("[GeoTest] badge hover enter and exit passed");
   host.QueueFree();
   GD.Print($"[GeoTest] available={ModelDb.AllCharacters.Contains(w)} single={w.CardPool.GetUnlockedCards(MegaCrit.Sts2.Core.Unlocks.UnlockState.none,CardMultiplayerConstraint.SingleplayerOnly).Count()}");
   foreach(var path in w.AssetPathsCharacterSelect.Concat(w.AssetPaths).Distinct())
    if(!string.IsNullOrEmpty(path)&&path.StartsWith("res://")&&!ResourceLoader.Exists(path))GD.Print("[GeoTest] missing "+path);
   var run=MegaCrit.Sts2.Core.Runs.RunState.CreateForTest([restored]);
   var state=new CombatState(runState:run);
   restored.ResetCombatState();
   state.AddPlayer(restored);
   var enemy=state.CreateCreature(ModelDb.Monster<MegaCrit.Sts2.Core.Models.Monsters.BigDummy>().ToMutable(),CombatSide.Enemy,null);
   state.AddCreature(enemy);
   enemy.Monster!.SetUpForCombat();
   enemy.Monster.RollMove([restored.Creature]);
   var ctx=new ThrowingPlayerChoiceContext();
   var self=restored.Creature;
   for(int i=0;i<2;i++)if(heart.ModifyHpLostAfterOsty(self,10,ValueProp.Move,enemy,null,DamagePreviewTiming.None)!=0)throw new Exception("preview");
   await heart.AfterModifyingHpLostAfterOsty();
   if(heart.ShieldValue!=5)throw new Exception("shield consumed twice");
   var jade=state.CreateCard<Jade01>(restored);
   await heart.Run(ctx,self,jade,null,"jade15/20",true,false);
   if(heart.ShieldValue!=25)throw new Exception("jade upgrade");
   GD.Print("[GeoTest] shield and upgrade passed, enemies="+state.HittableEnemies.Count);
   var strike=state.CreateCard<GeoStrike>(restored);
   int hp=enemy.CurrentHp;
   await heart.Run(ctx,enemy,strike,null,"hit6/9",false,false);
   GD.Print("[GeoTest] strike dealt "+(hp-enemy.CurrentHp));
   await heart.Run(ctx,self,jade,null,"pillar2 pulse1",false,false);
   GD.Print("[GeoTest] energy="+heart.DisplayAmount+" total damage="+(hp-enemy.CurrentHp));
   async Task Play<T>() where T:GeoCard{
    var m=state.CreateCard<T>(restored);
    var play=new CardPlay{Card=m,Player=restored,Target=enemy,ResultPile=PileType.Discard,Resources=default!,IsAutoPlay=false,PlayIndex=0,PlayCount=1};
    await m.TestPlay(ctx,play);
   }
   await Play<Jade01>();
   if(heart.ShieldValue!=40)throw new Exception("jade card");
   await Play<Spear02>();
   await Play<Spear01>();
   GD.Print("[GeoTest] spear and jade passed, total damage="+(hp-enemy.CurrentHp));
   await Play<Star02>();await Play<Star02>();await Play<Star02>();
   if(!heart.Ready)throw new Exception("energy");
   await Play<Meteor>();
   if(!enemy.IsStunned||heart.DisplayAmount!=5)throw new Exception("meteor effects");
   GD.Print("[GeoTest] meteor and stun passed, energy="+heart.DisplayAmount+" damage="+(hp-enemy.CurrentHp));
   await EventChecks.Check();
   if(System.Environment.GetEnvironmentVariable("GEO_EVENTS")=="1"){((SceneTree)Godot.Engine.GetMainLoop()).Quit();return;}
   await Synergy.Run();
  }catch(Exception ex){GD.Print("[GeoTest] failed "+ex);}
 }
}









