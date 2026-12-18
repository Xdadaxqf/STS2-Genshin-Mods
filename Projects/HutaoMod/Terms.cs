using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using Godot;
using HarmonyLib;
namespace HutaoMod;
[HarmonyPatch(typeof(CardModel),nameof(CardModel.IsValidTarget))]
internal static class FlowerTarget {
 static void Postfix(CardModel __instance, Creature? __0,ref bool __result){
  if(__result&&__instance is HT040&&__0!=null)__result=HatBase.Find(__instance.Owner)?.Flowers.ContainsKey(__0)==true;
 }
}
internal static class PlumTerms{
 internal static IEnumerable<IHoverTip> For(int i){
  if(i is 3 or 15 or 21 or 23 or 25 or 87)yield return Tip(0);
  if(i is 3 or 4 or 5 or 9 or >=27 and <=46 or 87)yield return Tip(1);
  if(i is 3 or 5 or 7 or 10 or 11 or 14 or 19 or 22 or 23 or 24 or 26)yield return Tip(2);
  if(i is 3 or 24 or 8 or 12 or 13 or 16 or 17 or 18 or 20)yield return Tip(3);
  if(i is >=47 and <=66)yield return HoverTipFactory.FromCard(ModelDb.Card<LittleGhost>());
 }
 static IHoverTip Tip(int i){
  var root="HUTAO_MOD_RULE_"+i;
  return new HoverTip(new LocString("cards",root+".title"),new LocString("cards",root+".description").GetFormattedText(),ResourceLoader.Load<Texture2D>("res://HutaoMod/Sign"+new[]{0,1,19,18}[i]+".ctex"));
 }
}
