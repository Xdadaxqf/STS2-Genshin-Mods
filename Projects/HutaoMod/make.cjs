const fs=require('fs'),assets=new Map,loc={powers:{},characters:{},cards:{},relics:{}}
function put(t,id,data){
 let stem='HUTAO_MOD_'+t.slice(0,-1).toUpperCase()+'_'+id.replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase()
 for(let [k,v] of Object.entries(data))loc[t][stem+'.'+k]=v
}
put('characters','Walnut',{title:'胡桃',titleObject:'胡桃',description:'往生堂第七十七代堂主。\n踏蝶而行，以血梅香照亮归途。',unlockText:'已解锁',pronounSubject:'她',pronounObject:'她',pronounPossessive:'她的',possessiveAdjective:'她的',cardsModifierTitle:'往生堂',cardsModifierDescription:'胡桃的卡牌',goldMonologue:'生意上门啦？',eventDeathPrevention:'来日方长',aromaPrinciple:'梅花'})
let cards=[
['PlumStrike','打击','造成{IfUpgraded:show:9|6}点伤害。'],
['PlumGuard','防御','获得{IfUpgraded:show:8|5}点格挡。'],
['ButterflyStep','蝶引来生','失去3点生命。本回合下{IfUpgraded:show:3|2}张攻击附加血梅香，半血时额外造成4点伤害。'],
['SecretSpear','秘传枪法','造成{IfUpgraded:show:12|9}点伤害。施加2层血梅香。'],
['SpiritSoothe','安神秘法','对全体造成{IfUpgraded:show:17|13}点伤害。命中带花目标回复3点生命，半血时改为6点。越线时可控血。每战上限6点。'],
['ButterflySpear','秘传枪法·蝶穿花','造成{IfUpgraded:show:16|12}点伤害。施加血梅香。本回合获得1次蝶舞。']]
const catalog=require('./catalog.cjs');catalog.setup(put);let alias={HT006:'LittleGhost',HT087:'ButterflySpear',R01:'PlumHat'}
cards.forEach(([id,title,description],i)=>{put('cards',id,{title,description});if(i<5)alias['HT00'+(i+1)]=id})
for(let [id,title,description] of [['PlumHat','乾坤泰卦帽','每场战斗首次进入半血时获得8点格挡。开战时已半血则在首回合开始时获得。'],['GoldenHat','乾坤泰卦帽·金蝶','每战首次进入半血时获得12点格挡，开战已半血也生效。每回合开始时若在半血，获得1次蝶舞。']])put('relics',id,{title,description,flavor:'梅花可不是绣上去的。你再闻闻？'})
for(let file of fs.readdirSync('obj/tex')){
 const raw=fs.readFileSync('obj/tex/'+file),w=raw.readUInt32LE(),h=raw.readUInt32LE(4),b=Buffer.alloc(52+w*h*4)
 b.write('GST2');[1,w,h,0,0xffffffff,0,0,0,0,w+h*65536,0,5].forEach((x,i)=>b.writeUInt32LE(x,4+i*4))
 for(let i=8,j=52;i<raw.length;i+=4,j+=4){b[j]=raw[i+2];b[j+1]=raw[i+1];b[j+2]=raw[i];b[j+3]=raw[i+3]}
 let key=file.split('.')[0];assets.set((alias[key]||key)+'.ctex',b)
}
assets.set('Walnut.ctex',assets.get('Face.ctex'))
for(let p of ['select.tscn','portrait.tscn'])assets.set(p,fs.readFileSync(p))
;[['彼岸蝶舞','仅本回合有效，最多3次。攻击牌消耗1次，给命中的敌人挂花。半血时每个目标的第一击额外造成4点伤害。'],['血梅香','每次施加叠2层，最多8层。己方回合末自动引爆。每层造成3点火焰伤害，半血时改为4点。每次引爆后保留一半层数，向下取整，归零凋谢。多人各自结算，显示总层数。'],['半血','付血后判定。生命≤50%进入彼岸，≤25%进入濒危，保留半血效果且每回合首次胡桃攻击命中额外造成4点伤害。'],['付血','用牌主动失去生命，无视格挡且不能致死。敌人造成的伤害不算付血。']].forEach(([t,s],i)=>{loc.cards['HUTAO_MOD_RULE_'+i+'.title']=t;loc.cards['HUTAO_MOD_RULE_'+i+'.description']=s})
loc.cards['HUTAO_MOD_CARD_SPIRIT_SOOTHE.selectionScreenPrompt']='选中此牌可只回复到当前状态上限，留空确认则正常回复。'
for(const [id,title,s] of [['FarShore','彼岸','生命不高于50%，半血效果生效。回复至半血以上时退出。'],['LastEmber','濒危','生命不高于25%，保留半血效果。每回合首次在濒危时用胡桃攻击牌命中，额外造成4点伤害，仅限一名目标的一击。']])
 put('powers',id,{title,description:s,smartDescription:s})
require('./extras.cjs')(loc,put)
put('cards','ButterflyVeil',{title:'蝶隐',description:'消耗1次蝶隐。直到下回合开始，敌方攻击对你的伤害减半，先于格挡。濒危时再获得8点格挡。每回合限用一次。'})
for(const [id,title,s] of [
 ['VeilStock','蝶隐','每战首次进入半血、每累计主动付血6点各获得1次，最多2次。回合开始或出牌后有空位时补入蝶隐牌，每回合至多补发一次。'],
 ['VeilProgress','蝶隐积累','数字为主动付血进度。每6点获得1次蝶隐。敌方伤害不计入，存满2次后进度清零并暂停积累。'],
 ['VeilGuard','蝶隐护身','直到下个己方回合开始，敌方每段攻击对你的伤害在格挡前减半。主动付血不受影响。']])
 put('powers',id,{title,description:s,smartDescription:s})
require('./pack.cjs')(loc,assets)
fs.writeFileSync('obj/index.json',JSON.stringify([...assets.keys()]))




