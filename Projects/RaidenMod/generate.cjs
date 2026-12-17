const fs=require('fs'), {cards,relics,events,outcomes}=JSON.parse(fs.readFileSync('data.json'))
const names='ThunderStrike ThunderGuard OpenEye Naginata MusouSlash Wish Light Violet Punish Wheel Thunderhill Dream Moment Swift Chase Flow Sweep Omen Curtain Vision Thousand Sit Store Focus Mirror Glimpse Shadow Centuries Seed Guard Return Drill Hands Duel Still Fear Wrath Mooncut Chalice Afterglow Twinbolt Armor Convergence Crane Reflection Twinshade Catch Riposte Eternity'.split(' ')
const expansion=require('./expansion.json')
for(const [id,title,kind,desc] of expansion){names.push(id);cards.push([title,kind,desc])}
const items='Musou Grass Milk Feather Hilt Bookmark Shell Friend'.split(' ')
const roads=['Statue','Puppet','Sweet','Spring']
const loc={powers:{},characters:{},cards:{},events:{},relics:{}},assets=new Map
let cs='namespace RaidenMod;\n'
function put(t,id,data){
 let stem='RAIDEN_MOD_'+t.slice(0,-1).toUpperCase()+'_'+id.replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase()
 for(let [k,v] of Object.entries(data))loc[t][stem+'.'+k]=v
}
put('characters','Narukami',{title:'雷电影',titleObject:'雷电影',description:'薙刀开眼，众愿归一。\n积攒愿力，施展无想的一刀。',unlockText:'已解锁',pronounSubject:'她',pronounObject:'她',pronounPossessive:'她的',possessiveAdjective:'她的',cardsModifierTitle:'一心净土',cardsModifierDescription:'雷电影的卡牌',goldMonologue:'可以买几杯团子牛奶？',eventDeathPrevention:'未竟的愿望',aromaPrinciple:'樱花'})
cards.forEach(([title,c,d],i)=>{
 let id=names[i],type=({攻:'Attack',技:'Skill',能:'Power'})[c[1]],rarity=({基:'Basic',衍:'Token',普:'Common',罕:'Uncommon',稀:'Rare'})[c[2]]
 let target=[10,16,35,42].includes(i)||expansion[i-49]?.[4]==='all'?'AllEnemies':type==='Attack'?'AnyEnemy':'Self'
 
 put('cards',id,{title,description:d.replace(/(\d+)\/(\d+)/g,'{IfUpgraded:show:$2|$1}'),selectionScreenPrompt:'选择一张手牌寄存至下回合。'})
 cs+='[RegisterCard(typeof(StormCards))] public sealed class '+id+'():EiCard('+[i,c[0],'CardType.'+type,'CardRarity.'+rarity,'TargetType.'+target].join(',')+');\n'
})
relics.forEach(([title,d],i)=>{
 const id=items[i],rarity=['Starter','Common','Common','Uncommon','Uncommon','Rare','Event','Event'][i]
 if(!i)d='每支付1点出牌能量获得1愿力，上限9。至少3愿力时自动获得无想的一刀，每回合可打出一次。'
 put('relics',id,{title:title.split(' ·')[0],description:d,flavor:'此身即是殊胜尊贵之身。'})
 cs+='[RegisterRelic(typeof(StormRelics))] public sealed class '+id+(i?'():EiRelic(RelicRarity.'+rarity+');':':EngineRelic {}')+'\n'
})
events.forEach(([title,intro,...options],i)=>{
 let data={title,'pages.INITIAL.description':intro}


 options.forEach((t,j)=>{let [a,b]=t.split('｜'),key='pages.INITIAL.options.R'+j
 data[key+'.title']=a;data[key+'.description']=b;data['pages.R'+j+'.description']=outcomes[i][j]})
 const [gold,paid,rest,healed]=[
 [
  "打扫石阶",
  "巫女递来酬金。最后一片落叶飘到你脚边。",
  "静听心愿",
  "石像下有许多细小的声音，渐渐合成一首安眠曲。"
 ],
 [
  "誊抄旧令",
  "墨迹未干，奉行所的报酬已经送到了。",
  "收刀静坐",
  "雷声远去，你终于能平稳地呼吸了。"
 ],
 [
  "帮忙送餐",
  "最后一瓶牛奶送到时，店主已为你备好了工钱。",
  "尝一口甜点",
  "团子软糯，甜味在舌尖留了很久。"
 ],
 [
  "照看花圃",
  "园丁收起水壶，把一袋金币递给你。",
  "树下小憩",
  "醒来时，花瓣盖满了你的披风。"
 ]
][i]
  for(const [key,label,desc,end] of [['GOLD',gold,'获得35金币。',paid],['REST',rest,'回复8点生命。',healed],['LEAVE','离开','不取走任何东西。','你退到一旁，等候同行的人。']]){
   const base='pages.INITIAL.options.'+key
   data[base+'.title']=label
   data[base+'.description']=desc
   data['pages.'+key+'.description']=end
  }
  put('events',roads[i],data)
 cs+='[RegisterSharedEvent] public sealed class '+roads[i]+'():EiEvent('+i+');\n'
})
loc.events['RAIDEN_MOD_LOCK.description']='条件不足或已拥有该遗物。'
;[['愿力','每实际支付1点出牌能量，获得1愿力。达到3点获得无想的一刀，9点时对全体造成36点伤害，返1能量并抽1张牌。'],['雷眼','每打出一张攻击牌，消耗1层并追击4点。跨回合保留。'],['一心净土','可寄存一张非复制手牌，无想的一刀除外。下回合取回，当回合减1费。'],['反制','每完全格挡一段攻击，消耗1层并反击6点。跨回合保留。']].forEach(([title,d],i)=>{
 loc.cards['RAIDEN_MOD_TERM_'+i+'.title']=title
 loc.cards['RAIDEN_MOD_TERM_'+i+'.description']=d
})
cs+='internal static class NewRules { public static bool Exhaust(int index)=>index is '+expansion.flatMap((x,i)=>x[4]==='exhaust'?[i+49]:[]).join(' or ')+'; }\n'
const counters={0:'charge',1:'eye',2:'counter',3:'triggers',4:'energy',5:'nextCharge',9:'wheel',11:'dream',17:'omen',20:'wide',26:'shadow',28:'seed',34:'still',36:'wrath',39:'afterglow',48:'eternity',56:'revolve',64:'raven',65:'stars',66:'iris',74:'seasons',75:'butterfly',82:'tiger',84:'bastion',18:'screen',83:'cascade'}
const labels=['愿力','雷眼','反制','雷眼追击','蓄能','待发愿力']
const details=['每支付1点出牌能量积攒1点，上限9。满轮拔刀对全体造成36点伤害，返1能量并抽1张牌。','打出攻击牌后消耗1层，追击4点伤害。跨回合保留。','每完全格挡一段敌方攻击，消耗1层，反击6点伤害。跨回合保留。']
details.push('本回合已触发雷眼的次数。万雷归寂每次增加4点伤害，升级后每次增加5点。','下回合额外获得的能量。','下回合开始时获得的愿力。')
const what={9:'额外愿力',11:'额外抽牌数',17:'每回合雷眼',20:'群体追击次数',26:'取回时的格挡',28:'剩余复制次数',34:'首次反制格挡',36:'反制额外伤害',39:'拔刀格挡',48:'首次反制获得的雷眼',56:'拔刀后获得的愿力',64:'首次追击格挡',65:'每三次追击获得的愿力',66:'追击额外伤害',74:'寄存获得的愿力',75:'取回获得的反制',82:'反制获得的雷眼',84:'计算格挡的层数上限',18:'本回合追击格挡',83:'本轮反制格挡'}
let levels='',calls=''
for(let [i,field] of Object.entries(counters)){
 let id='Storm'+i
 let description=details[i]||cards[i][2].replace(/\d+\/\d+/g,x=>x.replace('/','或'))+'\n数字表示'+what[i]+'。'
 put('powers',id,{title:labels[i]||cards[i][0],description,smartDescription:description})
 cs+='[RegisterPower] public sealed class '+id+'():StormStatus('+i+');\n'
 levels+=i+'=>s.'+field+','
 calls+='await SyncBadge<'+id+'>(c,'+i+');\n'
 assets.set(id+'.ctex',require('./icons.cjs')(i,tex(128,128,()=>[0,0,0,0])))
}
cs+='public abstract partial class EngineRelic { int Level(int k)=>k switch{'+levels+'_=>0}; async Task Sync(PlayerChoiceContext c){if(Me.IsDead||Me.CombatState==null||Battle.HittableEnemies.Count==0)return;\n'+calls+'}}\n'

fs.writeFileSync('Catalog.cs',cs)
function tex(w,h,fn){
 const b=Buffer.alloc(52+w*h*4);b.write('GST2');[1,w,h,0,0xffffffff,0,0,0,0,w+h*65536,0,5].forEach((x,i)=>b.writeUInt32LE(x,4+i*4))
 for(let y=0,p=52;y<h;y++)for(let x=0;x<w;x++){const col=fn(x,y);for(let a=0;a<4;a++)b[p++]=Math.min(255,Math.max(0,col[a]??255))}
 return b
}
const src=fs.readFileSync('obj/ei.raw').subarray(8)
function sample(x,y){let p=(Math.floor(y)*1024+Math.floor(x))*4;return [src[p+2],src[p+1],src[p],src[p+3]]}
assets.set('Ei.ctex',tex(1024,1536,sample))
assets.set('Narukami.ctex',tex(320,320,(x,y)=>sample(x+420,y+3)))
assets.set('Face.ctex',atlasEntry('Face'))
assets.set('Camp.ctex',atlasEntry('Camp'))
function atlasEntry(key){
 const b=fs.readFileSync('obj/'+key+'.raw')
 const w=b.readUInt32LE(0), h=b.readUInt32LE(4)
 return tex(w,h,(x,y)=>{
  const p=8+4*(y*w+x)
  return [b[p+2],b[p+1],b[p],b[p+3]]
 })
}
assets.set('Visitor.ctex',atlasEntry('visitor'))
assets.set('Poster.ctex',atlasEntry('poster'))
names.forEach((id,i)=>assets.set(id+'.ctex',atlasEntry('card'+i)))
items.forEach((id,i)=>assets.set(id+'.ctex',atlasEntry('relic'+i)))
roads.forEach((id,i)=>assets.set(id+'.ctex',atlasEntry('event'+i)))
for(const id of ['portrait','select'])assets.set(id+'.tscn',fs.readFileSync(id+'.tscn'))
require('./pack.cjs')(loc,assets)









