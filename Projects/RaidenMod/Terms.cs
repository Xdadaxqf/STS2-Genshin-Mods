using Godot;
using MegaCrit.Sts2.Core.Localization;
namespace RaidenMod;
internal static class Terms{
 internal static IEnumerable<IHoverTip> For(int index){
  int term=index switch{86=>1,87=>3,85=>0,>=49 and <=57=>0,>=58 and <=66=>1,>=67 and <=75=>2,2 or >=13 and <=20 or >=40 and <=42=>1,>=21 and <=28 or >=43 and <=45=>2,>=29 and <=36 or >=46=>3,_=>0};
  var stem="RAIDEN_MOD_TERM_"+term;
  yield return new HoverTip(new LocString("cards",stem+".title"),new LocString("cards",stem+".description").GetFormattedText(),ResourceLoader.Load<Texture2D>("res://RaidenMod/"+new[]{"Musou","Feather","Bookmark","Hilt"}[term]+".ctex"));
 }
}

