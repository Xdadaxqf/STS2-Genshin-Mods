using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Events;
namespace GeoMod;

// Only frame our own full-bleed paintings. Preserve the game's text & input nodes.
[HarmonyPatch(typeof(NEventLayout),nameof(NEventLayout.SetEvent))]
internal static class StoryArt{
 static readonly ConditionalWeakTable<NEventLayout,Action> Handlers=new();
 static void Postfix(NEventLayout __instance,EventModel eventModel){
  if(Handlers.TryGetValue(__instance,out var prev)){
   __instance.Resized-=prev;
   Handlers.Remove(__instance);
  }
  if(eventModel is not (RoadEvent or GoldVisit))return;
  var art=__instance.GetNodeOrNull<TextureRect>("%Portrait");
  if(art==null)return;
  Action fit=()=>{
   if(!GodotObject.IsInstanceValid(art)||!art.IsInsideTree())return;
   var view=__instance.Size;
   if(view.X<=0||view.Y<=0)return;
   var size=art.Size;
   if(size.X<=0||size.Y<=0)return;
   float scale=Mathf.Max((view.Y+28f)/size.Y,(view.X+24f)/size.X);
   float margin=Mathf.Clamp((size.X*scale-view.X)*.5f-6,0,72);
   art.PivotOffset=size*.5f;
   art.Scale=Vector2.One*scale;
   art.Position=(view-size)*.5f+new Vector2(margin,0);
  };
  fit();__instance.Resized+=fit;Handlers.Add(__instance,fit);
  if(eventModel.CurrentOptions.Count>=5&&__instance.GetNodeOrNull<Control>("VBoxContainer") is {} column){
   column.Position-=new Vector2(0,100);
   if(column.GetNodeOrNull<Control>("Spacer") is {} spacer)
    spacer.CustomMinimumSize=new Vector2(spacer.CustomMinimumSize.X,0);
  }
 }
}
