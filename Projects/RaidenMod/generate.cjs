const fs=require('fs'), {cards,relics,events,outcomes}=JSON.parse(fs.readFileSync('data.json'))
const names='ThunderStrike ThunderGuard OpenEye Naginata MusouSlash Wish Light Violet Punish Wheel Thunderhill Dream Moment Swift Chase Flow Sweep Omen Curtain Vision Thousand Sit Store Focus Mirror Glimpse Shadow Centuries Seed Guard Return Drill Hands Duel Still Fear Wrath Mooncut Chalice Afterglow Twinbolt Armor Convergence Crane Reflection Twinshade Catch Riposte Eternity'.split(' ')
const expansion=require('./expansion.json')
for(const [id,title,kind,desc] of expansion){names.push(id);cards.push([title,kind,desc])}
const items='Musou Grass Milk Feather Hilt Bookmark Shell Friend EternalMusou StormCrown TideGuard WishHalo'.split(' ')
const roads=['Statue','Puppet','Sweet','Spring']
const loc={powers:{},characters:{},cards:{},events:{},relics:{}},assets=new Map
let cs='namespace RaidenMod;\n'
function put(t,id,data){
 let stem='RAIDEN_MOD_'+t.slice(0,-1).toUpperCase()+'_'+id.replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase()
 for(let [k,v] of Object.entries(data))loc[t][stem+'.'+k]=v
}
put('characters','Narukami',{title:'雷电影',titleObject:'雷电影',description:'薙刀开眼，众愿归一。\n积攒愿力，施展无想的一刀。',unlockText:'已解锁',pronounSubject:'她',pronounObject:'她',pronounPossessive:'她的',possessiveAdjective:'她的',cardsModifierTitle:'一心净土',cardsModifierDescription:'雷电影的卡牌',goldMonologue:'可以买几杯团子牛奶？',eventDeathPrevention:'未竟的愿望',aromaPrinciple:'樱花'})
cards.forEach(([title,c,d],i)=>{
 let id=names[i],type=({攻:'Attack',技:'Skill',能:'Power'})[c[1]],rarity=({古:'Ancient',基:'Basic',衍:'Token',普:'Common',罕:'Uncommon',稀:'Rare'})[c[2]]
 let target=[10,16,35,42].includes(i)||expansion[i-49]?.[4]==='all'?'AllEnemies':type==='Attack'?'AnyEnemy':'Self'
 
 // The game renders Exhaust itself. Retain the keyword in the standalone guide.
 if([4,6,12,23,46].includes(i)||expansion[i-49]?.[4]==='exhaust')d=d.replace(/(?:^|。)消耗。$/,m=>m.startsWith('。')?'。':'')
 put('cards',id,{title,description:d.replace(/(\d+)\/(\d+)/g,'{IfUpgraded:show:$2|$1}'),selectionScreenPrompt:'选择一张手牌寄存至下回合。'})
 if(id==='Naginata')cs+='[RegisterArchaicToothTranscendence(typeof(DivineNaginata))]\n'
 cs+='[RegisterCard(typeof(StormCards))] public sealed class '+id+'():EiCard('+[i,c[0],'CardType.'+type,'CardRarity.'+rarity,'TargetType.'+target].join(',')+');\n'
})
relics.forEach(([title,d],i)=>{
 const id=items[i],rarity=['Starter','Common','Common','Uncommon','Uncommon','Rare','Event','Event','Ancient','Event','Event','Event'][i]
 put('relics',id,{title:title.split(' ·')[0],description:d,flavor:({StormCrown:'鸣雷越过群山，冠上两枚紫玉同时亮起。',TideGuard:'潮水退去后，礁石上还留着第二道刀痕。',WishHalo:'她听见千百个声音，一齐唤她归来。'})[id]||'此身即是殊胜尊贵之身。'})
 if(id==='Musou')cs+='[RegisterTouchOfOrobasRefinement(typeof(EternalMusou))]\n'
 cs+='[RegisterRelic(typeof(StormRelics))] public sealed class '+id+(id==='EternalMusou'?'():EngineRelic(RelicRarity.Ancient);':i?'():EiRelic(RelicRarity.'+rarity+');':':EngineRelic {}')+'\n'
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
;[['愿力','每支付1能量积攒1愿力。3点起可反复拔刀，每点造成5伤害。先触发雷眼再首次拔刀，未满轮返还2愿力，每回合首次拔刀回1能量并抽1张。9点时对全体造成伤害，数值见牌面，额外回1能量并抽1张。'],['雷眼','每打出一张攻击牌，消耗1层并追击6点。跨回合保留。'],['一心净土','可寄存一张非复制手牌，无想的一刀除外。下回合取回，当回合减1费。'],['反制','每完全格挡一段攻击，消耗1层并反击6点。跨回合保留。']].forEach(([title,d],i)=>{
 loc.cards['RAIDEN_MOD_TERM_'+i+'.title']=title
 loc.cards['RAIDEN_MOD_TERM_'+i+'.description']=d
})
cs+='internal static class NewRules { public static bool Exhaust(int index)=>index is '+expansion.flatMap((x,i)=>x[4]==='exhaust'?[i+49]:[]).join(' or ')+'; }\n'
const counters={0:'charge',1:'eye',2:'counter',3:'triggers',4:'energy',5:'nextCharge',9:'wheel',11:'dreams',17:'omen',20:'wide',26:'shadow',28:'seed',34:'still',36:'wrath',39:'afterglow',48:'eternity',56:'revolve',64:'raven',65:'stars',66:'iris',74:'seasons',75:'butterfly',82:'tiger',84:'bastion',18:'screen',83:'cascade',86:'storedDamage'}
const labels=['愿力','雷眼','反制','雷眼追击','蓄能','待发愿力']
labels[86]='溢出蓄伤'
const details={
86:'下一次满轮拔刀额外造成{Amount}点伤害。普通拔刀保留蓄伤。',
0:'当前有{Amount}点愿力，上限9。满轮拔刀对全体造成{Bonus}点伤害，额外获得1点能量并抽1张牌。',
1:'剩余{Amount}层雷眼。攻击后消耗1层，每次追击造成{Bonus}点伤害。跨回合保留。',
2:'剩余{Amount}层反制。完全格挡一段攻击后消耗1层，当前反击造成{Bonus}点伤害。',
3:'本回合已触发{Amount}次雷眼追击。',
4:'下回合额外获得{Amount}点能量。',5:'下回合开始时获得{Amount}点愿力。',
9:'每回合首次实际支付至少2点能量出牌时，额外获得{Amount}点愿力。',
11:'已蓄伤{Bonus}点，上限{Cap}。每溢出1愿力蓄伤{Rate}点。满轮释放并额外回{Amount}能量，抽{DrawCount}张牌。',
17:'每回合开始时获得{Amount}层雷眼。',18:'本回合每次触发雷眼，获得{Amount}点格挡。',
20:'每回合前{Amount}次雷眼追击对所有敌人生效。',
26:'每次取回寄存牌时，获得{Amount}点格挡和{Bonus}点愿力。',
28:'接下来{Amount}次取回攻击牌或技能牌时，获得一张本回合免费的临时复制。',
34:'每轮首次触发反制时，获得{Amount}点格挡。',
36:'反制额外造成{Amount}点伤害，每次反制获得{Bonus}点愿力。',
39:'每次拔刀时，获得{Amount}点格挡和{Bonus}层雷眼。',
48:'每轮首次反制时，获得{Amount}层雷眼，下回合额外获得{Bonus}点能量。',
56:'每回合至多触发一次，拔刀后立即获得{Amount}点愿力。',
64:'每回合首次触发雷眼时，获得{Amount}点格挡。',
65:'本回合每触发3次雷眼，获得{Amount}点愿力和{Bonus}点能量，抽{Bonus}张牌。',
66:'每次雷眼追击额外造成{Amount}点伤害。',
74:'每次成功寄存手牌时，获得{Amount}点愿力和{Bonus}层雷眼。',
75:'每次取回寄存牌时，获得{Amount}层反制，抽{Bonus}张牌。',
82:'每次反制时，额外获得{Amount}层雷眼。',
83:'本轮每次反制，额外获得{Amount}点格挡并反击{Bonus}点。',
84:'每回合开始时，每层反制提供3点格挡和1点愿力，最多计算{Amount}层。'}
let levels='',calls=''
for(let [i,field] of Object.entries(counters)){
 let id='Storm'+i
 let description=details[i]
 if(!description)throw Error('Missing status '+i)
 put('powers',id,{title:labels[i]||cards[i][0],description:description.replace("{Rate}","12").replace("{Cap}","144").replace("{DrawCount}","2").replaceAll("{Bonus}",({1:"6",2:"6",36:"2",0:"72",11:"0",26:"2",74:"2",83:"10"})[i]||"1"),smartDescription:description})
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
const bloom=require('./bloom.cjs')
function atlasEntry(key){
 const b=fs.readFileSync('obj/'+key+'.raw')
 const w=b.readUInt32LE(0), h=b.readUInt32LE(4)
 if(key.startsWith("card"))return require("./frame.cjs")(b,w,h,tex)
 return tex(w,h,(x,y)=>{
  const p=8+4*(y*w+x)
  const rgba=[b[p+2],b[p+1],b[p],b[p+3]];return key==="poster"?bloom(x,y,rgba):rgba
 })
}
assets.set('Visitor.ctex',atlasEntry('visitor'))
assets.set('Poster.ctex',atlasEntry('poster'))
names.forEach((id,i)=>assets.set(id+'.ctex',atlasEntry('card'+(id==='DivineNaginata'?3:i))))
items.forEach((id,i)=>assets.set(id+'.ctex',atlasEntry('relic'+(id==='EternalMusou'?0:i))))
roads.forEach((id,i)=>assets.set(id+'.ctex',atlasEntry('event'+i)))
for(const id of ['portrait','select'])assets.set(id+'.tscn',fs.readFileSync(id+'.tscn'))
require('./hands.cjs')(assets,tex)
require('./pack.cjs')(loc,assets)

