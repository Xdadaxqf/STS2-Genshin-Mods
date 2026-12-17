global using MegaCrit.Sts2.Core.HoverTips;
using Godot;
using MegaCrit.Sts2.Core.Localization;
namespace GeoMod;
internal static partial class Terms {
 internal static Texture2D Icon(string key)=>ResourceLoader.Load<Texture2D>("res://GeoMod/Tip"+key+".ctex");
 internal static HoverTip Tip(string key,string extra=""){
  string stem="GEO_MOD_TERM_"+key;
  return new HoverTip(new LocString("cards",stem+".title"),new LocString("cards",stem+".description").GetFormattedText()+extra,Icon(key));
 }
 internal static IEnumerable<IHoverTip> For(Type type){
  if(Keys.TryGetValue(type.Name,out var terms))
   foreach(var key in terms)yield return Tip(key);
 }
}
