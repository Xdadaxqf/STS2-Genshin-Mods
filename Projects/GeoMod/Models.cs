namespace GeoMod;
public abstract class GeoCard(int cost,int plus,CardType kind,CardRarity rarity,TargetType target,string family,string actions)
 :ModCardTemplate(cost,kind,rarity,target,rarity!=CardRarity.Token){
 protected override IEnumerable<IHoverTip> AdditionalHoverTips=>Terms.For(GetType());
 internal int BaseHits=>int.TryParse(actions.Split(' ').FirstOrDefault(a=>a.StartsWith("times"))?.Substring(5),out int hits)?hits:1;
 public override string CustomPortraitPath=>"res://GeoMod/"+GetType().Name+".ctex";
 public override IEnumerable<CardKeyword> CanonicalKeywords{
 get{
 if(actions.Contains("exhaust"))yield return CardKeyword.Exhaust;
 if(actions.Contains("ethereal"))yield return CardKeyword.Ethereal;
 if(actions.Contains("retain"))yield return CardKeyword.Retain;
 }}
 protected override HashSet<CardTag> CanonicalTags=>this switch{
  GeoStrike=>[CardTag.Strike],GeoGuard=>[CardTag.Defend],_=>base.CanonicalTags
 };
 public override CardPoolModel Pool=>ModelDb.CardPool<Strata>();
 protected override bool IsPlayable=>this is not Meteor||HeartLogic.Find(Owner)?.Ready==true;
 protected override void OnUpgrade(){if(plus!=CanonicalEnergyCost)EnergyCost.UpgradeBy(plus-CanonicalEnergyCost);}
 internal Task TestPlay(PlayerChoiceContext c,CardPlay play)=>OnPlay(c,play);
 protected override async Task OnPlay(PlayerChoiceContext c,CardPlay p){
 if(HeartLogic.Find(Owner) is {} h)await h.Run(c,p.Target,this,p,actions,IsUpgraded,family=="Spear");
 }
}
public abstract class SealBase(RelicRarity rarity):ModRelicTemplate{
 protected override IEnumerable<IHoverTip> AdditionalHoverTips=>Terms.For(GetType());
 public override RelicRarity Rarity=>rarity;
 public override string CustomIconPath=>"res://GeoMod/"+GetType().Name+".ctex";
 public override string CustomBigIconPath=>CustomIconPath;
 public override string CustomIconOutlinePath=>CustomIconPath;
}
public abstract class Vial(PotionRarity rarity,string actions):ModPotionTemplate{
 protected override IEnumerable<IHoverTip> AdditionalHoverTips=>Terms.For(GetType());
 public override PotionRarity Rarity=>rarity;
 public override PotionUsage Usage=>PotionUsage.CombatOnly;
 public override TargetType TargetType=>actions=="stun1"?TargetType.AnyEnemy:TargetType.Self;
 public override string CustomImagePath=>"res://GeoMod/"+GetType().Name+".ctex";
 public override string CustomOutlinePath=>CustomImagePath;
 internal Task TestUse(PlayerChoiceContext c,Creature? target)=>OnUse(c,target);
 protected override async Task OnUse(PlayerChoiceContext c,Creature? target){
 if(HeartLogic.Find(Owner) is {} h)await h.Run(c,target,null,null,actions,false,false);
 }
}






