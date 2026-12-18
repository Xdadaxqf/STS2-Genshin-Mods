using HarmonyLib;
namespace HutaoMod;

[RegisterPower] public sealed class FarShore():PlumStatus(88);
[RegisterPower] public sealed class LastEmber():PlumStatus(89);

internal static class Life {
 internal static int Tier(int hp,int max)=>hp<=0?0:hp<=max/4?2:hp<=max/2?1:0;
 internal static int Tier(Creature me)=>Tier(me.CurrentHp,me.MaxHp);
 internal static string Name(int level)=>level switch{2=>"濒危",1=>"彼岸",_=>"常态"};
 internal static int Cost(int id,Creature me)=>id switch{
  3=>3,8 or 12 or 16=>2,24=>Math.Clamp(me.CurrentHp-me.MaxHp/2,0,10),_=>0};
 internal static bool CanPay(int id,Creature me){
  int cost=Cost(id,me);
  return me.CurrentHp>cost&&(id!=24||cost>0);
 }
 internal static int Heal(Creature me,int left,bool limit=false){
  int tier=Tier(me);
  int ceiling=limit&&tier>0?me.MaxHp/(tier==2?4:2):me.MaxHp;
  return Math.Clamp(ceiling-me.CurrentHp,0,Math.Min(left,tier>0?6:3));
 }
 internal const int Bonus=4;
}

public abstract partial class HatBase {
 bool emberSpent;
 internal bool Paid=>paid;
 internal bool Ready=>!emberSpent;
 internal async Task RefreshLife(PlayerChoiceContext c){
  if(Me.IsDead||Me.CombatState==null)return;
  int tier=Life.Tier(Me);
  bool entering=tier==2?!Me.Powers.OfType<LastEmber>().Any():tier==1&&!Me.Powers.OfType<FarShore>().Any();
  await Show<LastEmber>(c,tier==2?1:0,Me);
  await Show<FarShore>(c,tier==1?1:0,Me);
  if(entering)PlumFx.Emit(Me,tier==2?"ember":"shore");
 }
}

// Keep out-of-combat descriptions and upgrade previews independent of the current run.
[HarmonyPatch(typeof(CardModel),nameof(CardModel.GetDescriptionForPile),new[]{typeof(PileType),typeof(Creature)})]
internal static class LifePreview {
 static void Postfix(CardModel __instance,PileType __0,ref string __result){
  if(__0!=PileType.Hand||__instance is not PlumCard card||!card.IsMutable||
     card.Owner?.Creature is not {} me||HatBase.Find(card.Owner) is not {} hat)return;
  int id=card.No,cost=Life.Cost(id,me),hp=me.CurrentHp-cost,tier=Life.Tier(hp,me.MaxHp);
  string note="";
  if(!Life.CanPay(id,me)){
   note=id==24&&cost==0?"需高于半血线 "+me.MaxHp/2:"生命不足，至少需 "+(cost+1)+" 点";
   __result+="\n[red]"+note+"[/red]";return;
  }
  if(cost>0)note=$"付血后 {hp} · {Life.Name(tier)}";
  else if(id==5){
   int heal=Life.Heal(me,hat.Heals),cap=Life.Heal(me,hat.Heals,true);
   note=!hat.AnyFlower?"当前无血梅香":heal>cap?$"可回复 {cap} 或 {heal} 点":$"可回复 {heal} 点";
  }
  else if(id is 13 or 17 or 20)note=hat.Paid?"本回合已付血":"本回合未付血";
  else if(id is 4 or 7 or 10 or 11 or 14 or 19 or 22 or 23 or 26)
   note=tier>0?Life.Name(tier)+" · 半血生效":"距彼岸 "+(hp-me.MaxHp/2)+" 点";
  if(tier==2&&hat.Ready&&card.Type==CardType.Attack)note+=(note==""?"":" · ")+"首击+"+Life.Bonus;
  if(note!="")__result+="\n[gold]"+note+"[/gold]";
 }
}
