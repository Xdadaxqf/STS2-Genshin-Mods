const fs=require('fs'),{cards}=require('./content.json')
const names=['PlumStrike','PlumGuard','ButterflyStep','SecretSpear','SpiritSoothe','LittleGhost']
const ids=cards.map((c,i)=>names[i]||(i===86?'ButterflySpear':c.id))
const prompt={21:'选择一张攻击牌加入手牌。',52:'可消耗一张手牌获得额外格挡。',53:'可消耗一张手牌抽两张牌。',58:'消耗至多两张手牌。',60:'可将一张小幽灵升级后放到抽牌堆顶。',62:'选择一张手牌消耗。',70:'选择要弃掉的牌，未选中的牌保持顺序。',71:'可弃一张牌并抽一张牌。',73:'选择一张手牌弃掉。',74:'选择一张手牌弃掉。',75:'可保留一张手牌。',78:'选择一张攻击或技能牌加入手牌。'}
const powers=[0,1],code=['namespace HutaoMod;']
cards.forEach((c,i)=>{
 let n=i+1,ty=({攻击:'Attack',技能:'Skill',能力:'Power'})[c.type],rar=({初始:'Basic',衍生:'Token',普通:'Common',罕见:'Uncommon',稀有:'Rare',远古:'Ancient'})[c.r]
 let target=[5,22,32,45,55,59,67,84].includes(n)?'AllEnemies':ty=='Attack'||[28,31,35,40].includes(n)?'AnyEnemy':'Self'
 if(n===4)code.push('[RegisterArchaicToothTranscendence(typeof(ButterflySpear))]')
 code.push('[RegisterCard(typeof(PlumCards))] public sealed class '+ids[i]+'():PlumCard('+n+','+c.cost+',CardType.'+ty+',CardRarity.'+rar+',TargetType.'+target+');')
 if(ty=='Power')powers.push(n)
})
for(let n of powers)code.push('[RegisterPower] public sealed class Sign'+n+'():PlumStatus('+n+');')
code.push('public abstract partial class HatBase { internal Task Badge(PlayerChoiceContext c,int n,int amount,Creature target)=>n switch{')
for(let n of powers)code.push(n+'=>Show<Sign'+n+'>(c,amount,target),')
code.push('_=>Task.CompletedTask};}')
fs.writeFileSync('Catalog.cs',code.join('\n'))
module.exports={ids,setup(put){
 for(let [i,c] of cards.entries()){
 let clean=s=>s.replace(/^保留。/,'').replace(/虚无。消耗。$|消耗。$/,'')
 let a=clean(c.base),b=clean(c.up)
 if(i<5||i===86)continue
 put('cards',ids[i],{title:c.name,description:a===b?a:'{IfUpgraded:show:'+b+'|'+a+'}',selectionScreenPrompt:prompt[i+1]||'选择一张牌。'})
 }
 for(let n of powers){
 let name=n===0?'彼岸蝶舞':n===1?'血梅香':cards[n-1].name
 let s=n===0?'本回合下列次数的攻击附加血梅香，半血时每名目标首击额外造成4点伤害。':n===1?'每次叠2层，最多8层。己方回合末引爆，每层3点火焰伤害，半血时4点。引爆后保留一半，向下取整，归零凋谢。多人各自结算，显示总层数。':cards[n-1].base+' 升级效果：'+cards[n-1].up
 put('powers','Sign'+n,{title:name,description:s,smartDescription:s})
 }
}}
